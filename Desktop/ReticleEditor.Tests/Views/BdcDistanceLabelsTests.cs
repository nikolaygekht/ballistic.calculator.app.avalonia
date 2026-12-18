using System.Linq;
using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator;
using BallisticCalculator.Reticle.Data;
using Gehtsoft.Measurements;
using ReticleEditor.Views;

namespace ReticleEditor.Tests.Views;

/// <summary>
/// "Show BDC distances" replaces the drop in each mark's preview label with the range the mark lands on, computed
/// from the reticle's zeroing data; the label stays where the overlay draws it, at the mark's text offset.
/// </summary>
public class BdcDistanceLabelsTests
{
    private static ReticleDefinition CreateReticle()
    {
        var reticle = new ReticleDefinition
        {
            Name = "TA31",
            Size = new ReticlePosition(16, 40, AngularUnit.MOA),
            Zero = new ReticlePosition(8, 4, AngularUnit.MOA),
            SightHeight = new Measurement<DistanceUnit>(2.4, DistanceUnit.Inch),
            ZeroDistance = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
            Ammunition = new Ammunition(
                new Measurement<WeightUnit>(62, WeightUnit.Grain),
                new BallisticCoefficient(0.151, DragTableId.G7),
                new Measurement<VelocityUnit>(3050, VelocityUnit.FeetPerSecond)),
        };
        reticle.BulletDropCompensator.Add(new ReticleBulletDropCompensatorPoint
        {
            Position = new ReticlePosition(0, -4.073, AngularUnit.MOA),
            TextOffset = new Measurement<AngularUnit>(3.2, AngularUnit.MOA),
            TextHeight = new Measurement<AngularUnit>(1.4, AngularUnit.MOA),
        });
        return reticle;
    }

    private static string[] OverlayTexts(MainWindow window)
        => window.ReticleCanvas.Overlay!.OfType<ReticleText>().Select(t => t.Text).ToArray();

    [AvaloniaFact]
    public void Unchecked_LabelShowsOnlyTheDrop()
    {
        // Arrange
        var window = new MainWindow();

        // Act
        window.LoadReticle(CreateReticle(), "ta31.reticle");

        // Assert
        window.ShowBdcDistances.IsChecked.Should().NotBe(true);
        OverlayTexts(window).Should().ContainSingle().Which.Should().Contain("moa");
    }

    [AvaloniaFact]
    public void Checked_LabelShowsTheDistanceInsteadOfTheDrop()
    {
        // Arrange
        var window = new MainWindow();
        window.LoadReticle(CreateReticle(), "ta31.reticle");

        // Act
        window.ShowBdcDistances.IsChecked = true;

        // Assert
        OverlayTexts(window).Should().ContainSingle().Which.Should().Be("300 m");
    }

    [AvaloniaFact]
    public void Checked_ThenUnchecked_ShowsTheDropAgain()
    {
        // Arrange
        var window = new MainWindow();
        window.LoadReticle(CreateReticle(), "ta31.reticle");
        window.ShowBdcDistances.IsChecked = true;

        // Act
        window.ShowBdcDistances.IsChecked = false;

        // Assert
        OverlayTexts(window).Should().ContainSingle().Which.Should().Contain("moa");
    }

    [AvaloniaFact]
    public void NewWindow_EmptyReticle_CheckboxDisabled()
    {
        // Act
        var window = new MainWindow();

        // Assert
        window.ShowBdcDistances.IsEnabled.Should().BeFalse();
    }

    [AvaloniaFact]
    public void CompleteZeroingData_CheckboxEnabled()
    {
        // Arrange
        var window = new MainWindow();

        // Act
        window.LoadReticle(CreateReticle(), "ta31.reticle");

        // Assert
        window.ShowBdcDistances.IsEnabled.Should().BeTrue();
    }

    [AvaloniaFact]
    public void IncompleteZeroingData_CheckboxDisabledAndLabelsKeepTheDrop()
    {
        // Arrange
        var window = new MainWindow();
        window.LoadReticle(CreateReticle(), "ta31.reticle");
        window.ShowBdcDistances.IsChecked = true;
        var reticle = CreateReticle();
        reticle.Ammunition = null;

        // Act
        window.LoadReticle(reticle, "ta31.reticle");

        // Assert
        window.ShowBdcDistances.IsEnabled.Should().BeFalse();
        OverlayTexts(window).Should().ContainSingle().Which.Should().Contain("moa");
    }

    [AvaloniaFact]
    public void LoadReticle_IsNotModified()
    {
        // Arrange
        var window = new MainWindow();
        window.ShowBdcDistances.IsChecked = true;

        // Act
        window.LoadReticle(CreateReticle(), "ta31.reticle");

        // Assert
        window.IsDirty.Should().BeFalse();
    }
}
