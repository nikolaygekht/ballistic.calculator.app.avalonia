using System.IO;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using AwesomeAssertions;
using BallisticCalculator.Panels.Panels;
using BallisticCalculator.Panels.Tests.Mocks;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Types;
using Gehtsoft.Measurements;
using Xunit;

namespace BallisticCalculator.Panels.Tests.Panels;

/// <summary>
/// The Rifle tab picks the scope by its reticle ("Select Reticle..." replaces the sight presets). Picking one
/// fills the sight height and click values the reticle carries; restoring a saved shot only attaches it.
/// </summary>
public class RiflePanelReticleTests
{
    private static string Shipped(string name) => Path.Combine(DataFolders.Reticles, name);

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static RiflePanel CreatePanel(string? nextFile)
        => new RiflePanel { FileDialogService = new MockFileDialogService { NextOpenResult = nextFile } };

    [AvaloniaFact]
    public void Initially_NoReticle()
    {
        // Act
        var panel = new RiflePanel();

        // Assert
        panel.Reticle.Should().BeNull();
        panel.ReticleNameText.Text.Should().Be("(none)");
        panel.ClearReticleButton.IsEnabled.Should().BeFalse();
    }

    [AvaloniaFact]
    public void SelectReticle_OpensTheReticleFolder()
    {
        // Arrange
        var service = new MockFileDialogService();
        var panel = new RiflePanel { FileDialogService = service };

        // Act
        Click(panel.SelectReticleButton);

        // Assert
        service.LastOpenOptions!.Title.Should().Be("Select Reticle");
        service.LastOpenOptions.InitialDirectory.Should().Be(DataFolders.Reticles);
        service.LastOpenOptions.Filters[0].Extensions.Should().BeEquivalentTo(new[] { "reticle" });
    }

    [AvaloniaFact]
    public void SelectReticle_FillsSightHeightAndClicks()
    {
        // Arrange
        var panel = CreatePanel(Shipped("pso-1.reticle"));
        ReticleDefinition? selected = null;
        panel.ReticleSelected += (_, r) => selected = r;

        // Act
        Click(panel.SelectReticleButton);

        // Assert
        panel.Reticle!.Name.Should().StartWith("PSO-1");
        panel.ReticleNameText.Text.Should().Be(panel.Reticle.Name);
        panel.ClearReticleButton.IsEnabled.Should().BeTrue();
        selected.Should().BeSameAs(panel.Reticle);

        var sight = panel.Sight!;
        sight.SightHeight.Should().Be(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter));
        sight.VerticalClick.Should().Be(new Measurement<AngularUnit>(0.5, AngularUnit.Thousand));
        sight.HorizontalClick.Should().Be(new Measurement<AngularUnit>(0.5, AngularUnit.Thousand));
    }

    [AvaloniaFact]
    public void SelectReticle_DoesNotTouchTheRifling()
    {
        // Arrange: the reticle's rifling is an assumed barrel, not the user's
        var panel = CreatePanel(Shipped("pso-1.reticle"));
        panel.Rifling = new Rifling(new Measurement<DistanceUnit>(240, DistanceUnit.Millimeter), TwistDirection.Right);

        // Act
        Click(panel.SelectReticleButton);

        // Assert
        panel.Rifling!.RiflingStep.Should().Be(new Measurement<DistanceUnit>(240, DistanceUnit.Millimeter));
    }

    [AvaloniaFact]
    public void SelectReticle_WithoutSightData_KeepsTheFields()
    {
        // Arrange: MOA-GRID carries no sight height and no clicks
        var panel = CreatePanel(Shipped("MOA-GRID.reticle"));
        var sight = new Sight(new Measurement<DistanceUnit>(50, DistanceUnit.Millimeter),
            new Measurement<AngularUnit>(0.25, AngularUnit.MOA), new Measurement<AngularUnit>(0.25, AngularUnit.MOA));
        panel.Sight = sight;

        // Act
        Click(panel.SelectReticleButton);

        // Assert
        panel.Reticle.Should().NotBeNull();
        panel.Sight!.SightHeight.Should().Be(sight.SightHeight);
        panel.Sight.VerticalClick.Should().Be(sight.VerticalClick);
        panel.Sight.HorizontalClick.Should().Be(sight.HorizontalClick);
    }

    [AvaloniaFact]
    public void SelectReticle_Cancelled_ChangesNothing()
    {
        // Arrange
        var panel = CreatePanel(Shipped("pso-1.reticle"));
        Click(panel.SelectReticleButton);
        var before = panel.Reticle;
        ((MockFileDialogService)panel.FileDialogService!).NextOpenResult = null;

        // Act
        Click(panel.SelectReticleButton);

        // Assert
        panel.Reticle.Should().BeSameAs(before);
    }

    [AvaloniaFact]
    public void SelectReticle_UnreadableFile_KeepsTheReticleAndSaysWhy()
    {
        // Arrange
        var path = Path.Combine(Path.GetTempPath(), $"broken-{System.Guid.NewGuid():N}.reticle");
        File.WriteAllText(path, "not xml");
        var panel = CreatePanel(path);

        try
        {
            // Act
            Click(panel.SelectReticleButton);

            // Assert
            panel.Reticle.Should().BeNull();
            panel.ReticleNameText.Text.Should().StartWith("Error:");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void SelectReticle_UnreadableFile_NamesTheReticleStillInUse()
    {
        // Arrange
        var path = Path.Combine(Path.GetTempPath(), $"broken-{System.Guid.NewGuid():N}.reticle");
        File.WriteAllText(path, "not xml");
        var panel = CreatePanel(Shipped("pso-1.reticle"));
        Click(panel.SelectReticleButton);
        var before = panel.Reticle!;
        ((MockFileDialogService)panel.FileDialogService!).NextOpenResult = path;

        try
        {
            // Act
            Click(panel.SelectReticleButton);

            // Assert
            panel.Reticle.Should().BeSameAs(before);
            panel.ReticleNameText.Text.Should().StartWith("Error:").And.EndWith($"(still using {before.Name})");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void ReticleProperty_RestoresWithoutTouchingTheFields()
    {
        // Arrange
        var panel = new RiflePanel();
        var sight = new Sight(new Measurement<DistanceUnit>(70, DistanceUnit.Millimeter),
            new Measurement<AngularUnit>(0.1, AngularUnit.MRad), new Measurement<AngularUnit>(0.1, AngularUnit.MRad));
        panel.Sight = sight;
        var reticle = new ReticleDefinition
        {
            Name = "Saved",
            SightHeight = new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter),
            VerticalClick = new Measurement<AngularUnit>(0.5, AngularUnit.Thousand),
        };
        var selectedRaised = false;
        panel.ReticleSelected += (_, _) => selectedRaised = true;

        // Act
        panel.Reticle = reticle;

        // Assert
        panel.Reticle.Should().BeSameAs(reticle);
        panel.ReticleNameText.Text.Should().Be("Saved");
        panel.Sight!.SightHeight.Should().Be(sight.SightHeight);
        panel.Sight.VerticalClick.Should().Be(sight.VerticalClick);
        selectedRaised.Should().BeFalse();
    }

    [AvaloniaFact]
    public void ClearReticle_DropsTheReticleOnly()
    {
        // Arrange
        var panel = CreatePanel(Shipped("pso-1.reticle"));
        Click(panel.SelectReticleButton);
        var changed = false;
        panel.Changed += (_, _) => changed = true;

        // Act
        Click(panel.ClearReticleButton);

        // Assert
        panel.Reticle.Should().BeNull();
        panel.ReticleNameText.Text.Should().Be("(none)");
        panel.ClearReticleButton.IsEnabled.Should().BeFalse();
        panel.Sight!.SightHeight.Should().Be(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter));
        changed.Should().BeTrue();
    }

    [AvaloniaFact]
    public void Clear_DropsTheReticle()
    {
        // Arrange
        var panel = CreatePanel(Shipped("pso-1.reticle"));
        Click(panel.SelectReticleButton);

        // Act
        panel.Clear();

        // Assert
        panel.Reticle.Should().BeNull();
        panel.ReticleNameText.Text.Should().Be("(none)");
    }
}
