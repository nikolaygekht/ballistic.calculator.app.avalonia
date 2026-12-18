using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator;
using Gehtsoft.Measurements;
using ReticleEditor.Views.Dialogs;

namespace ReticleEditor.Tests.Dialogs;

/// <summary>One mark of the custom turret scale: the label printed on the turret and its angle.</summary>
public class EditTurretMarkDialogTests
{
    [AvaloniaFact]
    public void Constructor_Mark_ControlsPopulated()
    {
        // Act
        var dialog = new EditTurretMarkDialog(new TurretMark("3", new Measurement<AngularUnit>(1.4, AngularUnit.Thousand)), AngularUnit.MOA);

        // Assert
        dialog.MarkNameBox.Text.Should().Be("3");
        dialog.AngleControl.GetValue<AngularUnit>().Should().Be(new Measurement<AngularUnit>(1.4, AngularUnit.Thousand));
    }

    [AvaloniaFact]
    public void Constructor_NewMark_EmptyInTheDefaultUnit()
    {
        // Act
        var dialog = new EditTurretMarkDialog(null, AngularUnit.MOA);

        // Assert
        dialog.MarkNameBox.Text.Should().BeNullOrEmpty();
        dialog.AngleControl.IsEmpty.Should().BeTrue();
    }

    [AvaloniaFact]
    public void TryAccept_Filled_ResultIsANewMark()
    {
        // Arrange
        var original = new TurretMark("3", new Measurement<AngularUnit>(1.4, AngularUnit.Thousand));
        var dialog = new EditTurretMarkDialog(original, AngularUnit.MOA);
        dialog.MarkNameBox.Text = " 4 ";
        dialog.AngleControl.SetValue(new Measurement<AngularUnit>(2.3, AngularUnit.Thousand));

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeTrue();
        dialog.Result!.Name.Should().Be("4");
        dialog.Result.Angle.Should().Be(new Measurement<AngularUnit>(2.3, AngularUnit.Thousand));
        original.Name.Should().Be("3", "the dialog does not edit the mark it was given");
    }

    [AvaloniaFact]
    public void TryAccept_NoNameNoAngle_RefusedWithTheReasons()
    {
        // Arrange
        var dialog = new EditTurretMarkDialog(null, AngularUnit.MOA);

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeFalse();
        dialog.Result.Should().BeNull();
        dialog.ProblemsText.Text.Should().Contain("label").And.Contain("angle");
    }

    [AvaloniaFact]
    public void TryAccept_NegativeAngle_Accepted()
    {
        // Arrange
        var dialog = new EditTurretMarkDialog(null, AngularUnit.MOA);
        dialog.MarkNameBox.Text = "50";
        dialog.AngleControl.SetValue(new Measurement<AngularUnit>(-0.5, AngularUnit.Thousand));

        // Act / Assert
        dialog.TryAccept().Should().BeTrue();
        dialog.Result!.Angle.Value.Should().Be(-0.5);
    }
}
