using System.IO;
using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Serialization;
using Gehtsoft.Measurements;
using ReticleEditor.Views;
using Xunit;

namespace ReticleEditor.Tests.Views;

/// <summary>
/// The reticle description (BallisticCalculator 1.1.14) is edited beside the name and committed with it by
/// Set; the zeroing data is edited in its own dialog, so the main window must only carry it through.
/// </summary>
public class ReticleDescriptionTests
{
    private static ReticleDefinition CreateReticle() => new ReticleDefinition
    {
        Name = "PSO-1",
        Description = "Rangefinder and BDC for 7.62x54R",
        Size = new ReticlePosition(10, 10, AngularUnit.Mil),
        Zero = new ReticlePosition(5, 5, AngularUnit.Mil),
    };

    [AvaloniaFact]
    public void LoadReticle_ShowsTheDescription()
    {
        // Arrange
        var window = new MainWindow();

        // Act
        window.LoadReticle(CreateReticle(), "pso1.reticle");

        // Assert
        window.ReticleDescription.Text.Should().Be("Rangefinder and BDC for 7.62x54R");
    }

    [AvaloniaFact]
    public void LoadReticle_NoDescription_ShowsEmpty()
    {
        // Arrange
        var window = new MainWindow();
        var reticle = CreateReticle();
        reticle.Description = null;

        // Act
        window.LoadReticle(reticle, "pso1.reticle");

        // Assert
        window.ReticleDescription.Text.Should().BeNullOrEmpty();
    }

    [AvaloniaFact]
    public void SetReticleParameters_CommitsTheDescription()
    {
        // Arrange
        var window = new MainWindow();
        window.LoadReticle(CreateReticle(), "pso1.reticle");

        // Act
        window.ReticleDescription.Text = "Updated";
        window.SetReticleParameters();

        // Assert
        window.CurrentReticle!.Description.Should().Be("Updated");
    }

    [AvaloniaFact]
    public void SetReticleParameters_BlankDescription_BecomesNull()
    {
        // Arrange — null keeps the attribute out of the file
        var window = new MainWindow();
        window.LoadReticle(CreateReticle(), "pso1.reticle");

        // Act
        window.ReticleDescription.Text = "   ";
        window.SetReticleParameters();

        // Assert
        window.CurrentReticle!.Description.Should().BeNull();
    }

    [AvaloniaFact]
    public void EditingTheDescription_MarksTheDocumentDirty()
    {
        // Arrange
        var window = new MainWindow();
        window.LoadReticle(CreateReticle(), "pso1.reticle");

        // Act
        window.ReticleDescription.Text = "Something else";

        // Assert
        window.IsDirty.Should().BeTrue();
    }

    [AvaloniaFact]
    public void SaveToFile_KeepsTheZeroingDataOfALoadedReticle()
    {
        // Arrange — the parameter fields are committed on save; that must not wipe what they do not show
        var reticle = CreateReticle();
        reticle.SightHeight = new Measurement<DistanceUnit>(5.5, DistanceUnit.Centimeter);
        reticle.ZeroDistance = new Measurement<DistanceUnit>(100, DistanceUnit.Meter);
        reticle.VerticalOffset = new Measurement<DistanceUnit>(-2, DistanceUnit.Centimeter);
        reticle.Ammunition = new Ammunition(
            new Measurement<WeightUnit>(9.8, WeightUnit.Gram),
            new BallisticCoefficient(0.187, DragTableId.G7),
            new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond));
        reticle.Rifling = new Rifling(new Measurement<DistanceUnit>(240, DistanceUnit.Millimeter), TwistDirection.Right);

        var window = new MainWindow();
        window.LoadReticle(reticle, "pso1.reticle");
        var path = Path.Combine(Path.GetTempPath(), $"description-{System.Guid.NewGuid():N}.reticle");

        try
        {
            // Act
            window.SaveToFile(path);
            var copy = BallisticXmlDeserializer.ReadFromFile<ReticleDefinition>(path);

            // Assert
            copy.Description.Should().Be("Rangefinder and BDC for 7.62x54R");
            copy.SightHeight.Should().Be(new Measurement<DistanceUnit>(5.5, DistanceUnit.Centimeter));
            copy.ZeroDistance.Should().Be(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
            copy.VerticalOffset.Should().Be(new Measurement<DistanceUnit>(-2, DistanceUnit.Centimeter));
            copy.Ammunition!.MuzzleVelocity.Should().Be(new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond));
            copy.Rifling!.Direction.Should().Be(TwistDirection.Right);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
