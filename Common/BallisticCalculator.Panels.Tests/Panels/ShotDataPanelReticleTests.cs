using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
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
/// The shot carries its reticle. Picking one on the Rifle tab offers the reticle's zeroing data (zero distance,
/// vertical offset, ammunition) for the Zero tab; restoring a saved shot only attaches the reticle.
/// </summary>
public class ShotDataPanelReticleTests
{
    private static string Shipped(string name) => Path.Combine(DataFolders.Reticles, name);

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static ShotData CreateShot(ReticleDefinition? reticle) => new()
    {
        Ammunition = new AmmunitionLibraryEntry
        {
            Name = "Test Ammo",
            Ammunition = new Ammunition
            {
                Weight = new Measurement<WeightUnit>(168, WeightUnit.Grain),
                BallisticCoefficient = new BallisticCoefficient(0.462, DragTableId.G1),
                MuzzleVelocity = new Measurement<VelocityUnit>(2650, VelocityUnit.FeetPerSecond),
            },
        },
        Weapon = new Rifle(
            new Sight(new Measurement<DistanceUnit>(50, DistanceUnit.Millimeter),
                      new Measurement<AngularUnit>(0.25, AngularUnit.MOA),
                      new Measurement<AngularUnit>(0.25, AngularUnit.MOA)),
            new ZeroingParameters(new Measurement<DistanceUnit>(200, DistanceUnit.Meter), null, null)),
        Zeroing = new ZeroingData { Distance = new Measurement<DistanceUnit>(200, DistanceUnit.Meter) },
        Atmosphere = new Atmosphere(),
        Parameters = new ShotParameters
        {
            MaximumDistance = new Measurement<DistanceUnit>(1000, DistanceUnit.Meter),
            Step = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
        },
        Reticle = reticle,
    };

    /// <summary>A panel holding a complete shot, whose reticle picker returns <paramref name="file"/>.</summary>
    private static (ShotDataPanel Panel, List<string> Prompts) CreatePanel(string? file, bool answer)
    {
        var prompts = new List<string>();
        var panel = new ShotDataPanel
        {
            FileDialogService = new MockFileDialogService { NextOpenResult = file },
            ConfirmReticleZeroing = message =>
            {
                prompts.Add(message);
                return Task.FromResult(answer);
            },
        };
        panel.ShotData = CreateShot(null);
        return (panel, prompts);
    }

    #region The reticle travels with the shot

    [AvaloniaFact]
    public void ShotData_CarriesTheReticle()
    {
        // Arrange
        var panel = new ShotDataPanel();
        var reticle = new ReticleDefinition { Name = "Saved" };

        // Act
        panel.ShotData = CreateShot(reticle);

        // Assert
        panel.ShotData!.Reticle.Should().BeSameAs(reticle);
        panel.Validate().ShotData!.Reticle.Should().BeSameAs(reticle);
    }

    [AvaloniaFact]
    public void ShotData_Restoring_KeepsTheSavedSightAndZero()
    {
        // Arrange: the reticle says 65 mm / 0.5 ths / 100 m, the saved shot says otherwise
        var panel = new ShotDataPanel();
        var reticle = new ReticleDefinition
        {
            Name = "Saved",
            SightHeight = new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter),
            VerticalClick = new Measurement<AngularUnit>(0.5, AngularUnit.Thousand),
            ZeroDistance = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
        };

        // Act
        panel.ShotData = CreateShot(reticle);

        // Assert
        var shot = panel.ShotData!;
        shot.Weapon!.Sight.SightHeight.Should().Be(new Measurement<DistanceUnit>(50, DistanceUnit.Millimeter));
        shot.Weapon.Sight.VerticalClick.Should().Be(new Measurement<AngularUnit>(0.25, AngularUnit.MOA));
        shot.Zeroing!.Distance.Should().Be(new Measurement<DistanceUnit>(200, DistanceUnit.Meter));
    }

    [AvaloniaFact]
    public void FileDialogService_ReachesTheRifleTab()
    {
        // Arrange
        var service = new MockFileDialogService();

        // Act
        var panel = new ShotDataPanel { FileDialogService = service };

        // Assert
        panel.RifleSubPanel.FileDialogService.Should().BeSameAs(service);
    }

    #endregion

    #region Picking a reticle offers its zero

    [AvaloniaFact]
    public void PickReticleWithZero_Accepted_FillsTheZeroTab()
    {
        // Arrange
        var (panel, prompts) = CreatePanel(Shipped("pso-1.reticle"), answer: true);

        // Act
        Click(panel.RifleSubPanel.SelectReticleButton);

        // Assert
        prompts.Should().ContainSingle().Which.Should().Contain("PSO-1").And.Contain("100");
        var zeroing = panel.ShotData!.Zeroing!;
        zeroing.Distance.Should().Be(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
        zeroing.Ammunition!.MuzzleVelocity.Should().Be(new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond));
        zeroing.Ammunition.Weight.Should().Be(new Measurement<WeightUnit>(9.6, WeightUnit.Gram));
        panel.ShotData.Ammunition!.Name.Should().Be("Test Ammo", "the reticle's ammunition is the zero ammunition, not the shot's");
    }

    [AvaloniaFact]
    public void PickReticleWithZero_Declined_LeavesTheZeroTab()
    {
        // Arrange
        var (panel, prompts) = CreatePanel(Shipped("pso-1.reticle"), answer: false);

        // Act
        Click(panel.RifleSubPanel.SelectReticleButton);

        // Assert
        prompts.Should().ContainSingle();
        var zeroing = panel.ShotData!.Zeroing!;
        zeroing.Distance.Should().Be(new Measurement<DistanceUnit>(200, DistanceUnit.Meter));
        zeroing.Ammunition.Should().BeNull();
        panel.ShotData.Weapon!.Sight.SightHeight.Should().Be(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter),
            "the sight is filled from the reticle either way");
    }

    [AvaloniaFact]
    public void PickReticleWithoutZero_DoesNotAsk()
    {
        // Arrange: MOA-GRID carries a description only
        var (panel, prompts) = CreatePanel(Shipped("MOA-GRID.reticle"), answer: true);

        // Act
        Click(panel.RifleSubPanel.SelectReticleButton);

        // Assert
        prompts.Should().BeEmpty();
        panel.ShotData!.Reticle!.Should().NotBeNull();
        panel.ShotData.Zeroing!.Distance.Should().Be(new Measurement<DistanceUnit>(200, DistanceUnit.Meter));
    }

    /// <summary>The first use: a new, empty dialog, the reticle picked before anything else.</summary>
    [AvaloniaFact]
    public void EmptyDialog_PickReticleWithZero_Accepted_MakesAShot()
    {
        // Arrange
        var panel = new ShotDataPanel
        {
            FileDialogService = new MockFileDialogService { NextOpenResult = Shipped("pso-1.reticle") },
            ConfirmReticleZeroing = _ => Task.FromResult(true),
        };

        // Act
        Click(panel.RifleSubPanel.SelectReticleButton);
        panel.AmmoLibPanel.LibraryEntry = CreateShot(null).Ammunition;

        // Assert
        var (shot, empty, incomplete, problems) = panel.Validate();
        shot!.Reticle!.Name.Should().StartWith("PSO-1");
        shot.Weapon!.Sight.SightHeight.Should().Be(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter));
        shot.Weapon.Zero.Distance.Should().Be(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
        shot.Zeroing!.Ammunition!.MuzzleVelocity.Should().Be(new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond));
        empty.Should().NotContain("Rifle");
        incomplete.Should().BeEmpty();
        problems.Should().BeEmpty();
    }

    /// <summary>Most shipped reticles carry no sight data: the Rifle tab stays "not filled", the reticle stays on.</summary>
    [AvaloniaFact]
    public void EmptyDialog_PickReticleWithoutSightData_KeepsTheReticle()
    {
        // Arrange
        var panel = new ShotDataPanel
        {
            FileDialogService = new MockFileDialogService { NextOpenResult = Shipped("MOA-GRID.reticle") },
            ConfirmReticleZeroing = _ => Task.FromResult(true),
        };

        // Act
        Click(panel.RifleSubPanel.SelectReticleButton);
        panel.AmmoLibPanel.LibraryEntry = CreateShot(null).Ammunition;

        // Assert
        var (shot, empty, _, _) = panel.Validate();
        empty.Should().Contain("Rifle");
        shot!.Reticle!.Should().BeSameAs(panel.RifleSubPanel.Reticle);
    }

    [AvaloniaFact]
    public void ApplyReticleZeroing_VerticalOffset_KeepsTheHorizontal()
    {
        // Arrange
        var panel = new ShotDataPanel();
        var shot = CreateShot(null);
        shot.Zeroing!.HorizontalOffset = new Measurement<DistanceUnit>(3, DistanceUnit.Centimeter);
        panel.ShotData = shot;
        var reticle = new ReticleDefinition
        {
            Name = "Offset",
            ZeroDistance = new Measurement<DistanceUnit>(300, DistanceUnit.Meter),
            VerticalOffset = new Measurement<DistanceUnit>(-5, DistanceUnit.Centimeter),
        };

        // Act
        panel.ApplyReticleZeroing(reticle);

        // Assert
        var zeroing = panel.ShotData!.Zeroing!;
        zeroing.Distance.Should().Be(new Measurement<DistanceUnit>(300, DistanceUnit.Meter));
        zeroing.VerticalOffset.Should().Be(new Measurement<DistanceUnit>(-5, DistanceUnit.Centimeter));
        zeroing.HorizontalOffset.Should().Be(new Measurement<DistanceUnit>(3, DistanceUnit.Centimeter));
    }

    [AvaloniaFact]
    public void DescribeReticleZeroing_NamesWhatWillBeSet()
    {
        // Arrange
        var reticle = new ReticleDefinition
        {
            Name = "PSO-1",
            ZeroDistance = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
            VerticalOffset = new Measurement<DistanceUnit>(2, DistanceUnit.Centimeter),
            Ammunition = new Ammunition(new Measurement<WeightUnit>(9.6, WeightUnit.Gram),
                new BallisticCoefficient(0.4, DragTableId.G1), new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond)),
        };

        // Act
        var text = ShotDataPanel.DescribeReticleZeroing(reticle);

        // Assert
        text.Should().Contain("PSO-1").And.Contain("100").And.Contain("2").And.Contain("830");
    }

    [AvaloniaFact]
    public void DescribeReticleZeroing_NoZeroData_Null()
    {
        // Act / Assert
        ShotDataPanel.DescribeReticleZeroing(new ReticleDefinition { Name = "Grid" }).Should().BeNull();
    }

    #endregion
}
