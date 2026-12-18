using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Types;
using BallisticCalculator.Views;
using BallisticCalculator.Views.Dialogs;

namespace BallisticCalculator.Tests.Views;

/// <summary>
/// The trajectory window opens with the shot's reticle. A reticle loaded in the window is the window's own
/// business: it survives edits of the shot that keep the same reticle, and never goes back into the shot.
/// </summary>
public class TrajectoryViewReticleTests
{
    [AvaloniaFact]
    public void ShotWithReticle_OpensIt()
    {
        // Arrange
        var view = new TrajectoryView();
        var reticle = new ReticleDefinition { Name = "PSO-1" };

        // Act
        view.ShotData = new ShotData { Reticle = reticle };

        // Assert
        view.ReticleControl.Reticle.Should().BeSameAs(reticle);
    }

    [AvaloniaFact]
    public void ShotWithoutReticle_KeepsTheWindowsReticle()
    {
        // Arrange
        var view = new TrajectoryView();
        var own = new ReticleDefinition { Name = "Loaded in the window" };
        view.ReticleControl.Reticle = own;

        // Act
        view.ShotData = new ShotData();

        // Assert
        view.ReticleControl.Reticle.Should().BeSameAs(own);
    }

    [AvaloniaFact]
    public void ShotEditedWithTheSameReticle_KeepsTheReticleLoadedInTheWindow()
    {
        // Arrange
        var view = new TrajectoryView();
        var shotReticle = new ReticleDefinition { Name = "PSO-1" };
        view.ShotData = new ShotData { Reticle = shotReticle };
        var own = new ReticleDefinition { Name = "Loaded in the window" };
        view.ReticleControl.Reticle = own;

        // Act: the shot dialog hands back a new ShotData carrying the same reticle
        var edited = new ShotData { Reticle = shotReticle };
        view.ShotData = edited;

        // Assert
        view.ReticleControl.Reticle.Should().BeSameAs(own);
        edited.Reticle.Should().BeSameAs(shotReticle, "the window never writes its reticle into the shot");
    }

    [AvaloniaFact]
    public void ShotGetsAnotherReticle_OpensIt()
    {
        // Arrange
        var view = new TrajectoryView();
        view.ShotData = new ShotData { Reticle = new ReticleDefinition { Name = "PSO-1" } };
        var other = new ReticleDefinition { Name = "TA31" };

        // Act
        view.ShotData = new ShotData { Reticle = other };

        // Assert
        view.ReticleControl.Reticle.Should().BeSameAs(other);
    }

    [AvaloniaFact]
    public void ShotParametersDialog_AsksAboutTheReticleZero()
    {
        // Act
        var dialog = new ShotParametersDialog(MeasurementSystem.Metric);

        // Assert
        dialog.ShotDataPanel.ConfirmReticleZeroing.Should().NotBeNull();
    }
}
