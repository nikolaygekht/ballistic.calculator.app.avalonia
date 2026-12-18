using System.IO;
using System.Linq;
using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Serialization;
using Gehtsoft.Measurements;
using ReticleEditor.Views.Dialogs;

namespace ReticleEditor.Tests.Dialogs;

/// <summary>
/// The scope's turrets, carried by the reticle since BallisticCalculator 1.1.14.1: the click values of the
/// standard vertical and horizontal turrets and a custom vertical scale (a name, the mark the turret is set to
/// when zeroed, and an ordered list of labeled marks with their angles — e.g. the PSO-1 drum, 1 to 10).
/// The dialog writes into the reticle only on OK.
/// </summary>
public class EditTurretsDialogTests
{
    private static TurretMark Mark(string name, double thousands)
        => new TurretMark(name, new Measurement<AngularUnit>(thousands, AngularUnit.Thousand));

    private static ReticleDefinition CreatePso1() => new ReticleDefinition
    {
        Name = "PSO-1",
        Size = new ReticlePosition(20, 20, AngularUnit.Thousand),
        Zero = new ReticlePosition(10, 10, AngularUnit.Thousand),
        VerticalClick = new Measurement<AngularUnit>(0.5, AngularUnit.Thousand),
        HorizontalClick = new Measurement<AngularUnit>(0.5, AngularUnit.Thousand),
        VerticalScale = new TurretScale("PSO-1 elevation", "1", new[] { Mark("1", 0), Mark("2", 0.6), Mark("3", 1.4) }),
    };

    private static string[] Names(EditTurretsDialog dialog) => dialog.Marks.Select(m => m.Name).ToArray();

    #region Populate

    [AvaloniaFact]
    public void Constructor_FullReticle_ControlsPopulated()
    {
        // Act
        var dialog = new EditTurretsDialog(CreatePso1());

        // Assert
        dialog.VerticalClickControl.GetValue<AngularUnit>().Should().Be(new Measurement<AngularUnit>(0.5, AngularUnit.Thousand));
        dialog.HorizontalClickControl.GetValue<AngularUnit>().Should().Be(new Measurement<AngularUnit>(0.5, AngularUnit.Thousand));
        dialog.ScaleNameBox.Text.Should().Be("PSO-1 elevation");
        Names(dialog).Should().Equal("1", "2", "3");
        dialog.MarksList.ItemCount.Should().Be(3);
        dialog.ZeroMarkCombo.SelectedItem.Should().Be("1");
    }

    [AvaloniaFact]
    public void Constructor_NoTurretData_Empty()
    {
        // Act
        var dialog = new EditTurretsDialog(new ReticleDefinition());

        // Assert
        dialog.VerticalClickControl.IsEmpty.Should().BeTrue();
        dialog.HorizontalClickControl.IsEmpty.Should().BeTrue();
        dialog.ScaleNameBox.Text.Should().BeNullOrEmpty();
        dialog.Marks.Should().BeEmpty();
        dialog.ZeroMarkCombo.SelectedIndex.Should().Be(0, "the first item is \"(none)\"");
    }

    [AvaloniaFact]
    public void ListOperations_DoNotTouchTheReticleBeforeOk()
    {
        // Arrange
        var reticle = CreatePso1();
        var dialog = new EditTurretsDialog(reticle);

        // Act
        dialog.MarksList.SelectedIndex = 0;
        dialog.DeleteSelectedMark();

        // Assert
        reticle.VerticalScale!.Marks.Should().HaveCount(3);
    }

    #endregion

    #region List operations

    [AvaloniaFact]
    public void AddMark_AppendsAndSelects()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());

        // Act
        dialog.AddMark(Mark("4", 2.3));

        // Assert
        Names(dialog).Should().Equal("1", "2", "3", "4");
        dialog.MarksList.SelectedIndex.Should().Be(3);
        dialog.ZeroMarkCombo.Items.Should().Contain("4");
    }

    [AvaloniaFact]
    public void ReplaceSelectedMark_ReplacesInPlace()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());
        dialog.MarksList.SelectedIndex = 1;

        // Act
        dialog.ReplaceSelectedMark(Mark("2a", 0.7));

        // Assert
        Names(dialog).Should().Equal("1", "2a", "3");
        dialog.Marks[1].Angle.Should().Be(new Measurement<AngularUnit>(0.7, AngularUnit.Thousand));
        dialog.MarksList.SelectedIndex.Should().Be(1);
    }

    [AvaloniaFact]
    public void ReplaceSelectedMark_RenamingTheZeroMark_KeepsItTheZero()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());
        dialog.MarksList.SelectedIndex = 0;

        // Act
        dialog.ReplaceSelectedMark(Mark("100", 0));

        // Assert
        dialog.ZeroMarkCombo.SelectedItem.Should().Be("100");
    }

    [AvaloniaFact]
    public void DeleteSelectedMark_RemovesAndSelectsTheNext()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());
        dialog.MarksList.SelectedIndex = 1;

        // Act
        dialog.DeleteSelectedMark();

        // Assert
        Names(dialog).Should().Equal("1", "3");
        dialog.MarksList.SelectedIndex.Should().Be(1);
    }

    [AvaloniaFact]
    public void DeleteSelectedMark_TheZeroMark_ZeroBecomesNone()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());
        dialog.MarksList.SelectedIndex = 0;

        // Act
        dialog.DeleteSelectedMark();

        // Assert
        dialog.ZeroMarkCombo.SelectedIndex.Should().Be(0);
    }

    [AvaloniaFact]
    public void MoveSelectedMark_Up()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());
        dialog.MarksList.SelectedIndex = 2;

        // Act
        dialog.MoveSelectedMark(-1);

        // Assert
        Names(dialog).Should().Equal("1", "3", "2");
        dialog.MarksList.SelectedIndex.Should().Be(1);
    }

    [AvaloniaFact]
    public void MoveSelectedMark_DownPastTheEnd_DoesNothing()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());
        dialog.MarksList.SelectedIndex = 2;

        // Act
        dialog.MoveSelectedMark(1);

        // Assert
        Names(dialog).Should().Equal("1", "2", "3");
        dialog.MarksList.SelectedIndex.Should().Be(2);
    }

    [Fact]
    public void Format_RoundsAwayFloatingPointNoise()
    {
        // Act
        var text = EditTurretsDialog.Format(new TurretMark("4", new Measurement<AngularUnit>(3 * 0.7, AngularUnit.Thousand)));

        // Assert
        text.Should().Be("4:  2.1 ths");
    }

    [AvaloniaFact]
    public void ButtonStates_FollowTheSelection()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());

        // Act
        dialog.MarksList.SelectedIndex = 0;

        // Assert
        dialog.EditButton.IsEnabled.Should().BeTrue();
        dialog.DeleteButton.IsEnabled.Should().BeTrue();
        dialog.UpButton.IsEnabled.Should().BeFalse();
        dialog.DownButton.IsEnabled.Should().BeTrue();
    }

    #endregion

    #region Accept

    [AvaloniaFact]
    public void TryAccept_Edited_ReticleHasTheEdits()
    {
        // Arrange
        var reticle = CreatePso1();
        var dialog = new EditTurretsDialog(reticle);
        dialog.VerticalClickControl.SetValue(new Measurement<AngularUnit>(0.25, AngularUnit.MOA));
        dialog.ScaleNameBox.Text = "Drum";
        dialog.AddMark(Mark("4", 2.3));
        dialog.ZeroMarkCombo.SelectedItem = "2";

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeTrue();
        dialog.Changed.Should().BeTrue();
        reticle.VerticalClick.Should().Be(new Measurement<AngularUnit>(0.25, AngularUnit.MOA));
        reticle.VerticalScale!.Name.Should().Be("Drum");
        reticle.VerticalScale.ZeroMark.Should().Be("2");
        reticle.VerticalScale.Marks.Select(m => m.Name).Should().Equal("1", "2", "3", "4");
    }

    [AvaloniaFact]
    public void TryAccept_NothingEdited_NotChanged()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());

        // Act
        dialog.TryAccept();

        // Assert
        dialog.Changed.Should().BeFalse();
    }

    [AvaloniaFact]
    public void TryAccept_ClearedClicksAndNoMarks_BecomeNull()
    {
        // Arrange
        var reticle = CreatePso1();
        var dialog = new EditTurretsDialog(reticle);
        dialog.VerticalClickControl.Value = null;
        dialog.HorizontalClickControl.Value = null;
        for (int i = 0; i < 3; i++)
        {
            dialog.MarksList.SelectedIndex = 0;
            dialog.DeleteSelectedMark();
        }

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeTrue();
        dialog.Changed.Should().BeTrue();
        reticle.VerticalClick.Should().BeNull();
        reticle.HorizontalClick.Should().BeNull();
        reticle.VerticalScale.Should().BeNull("a scale without marks is no custom scale");
    }

    [AvaloniaFact]
    public void TryAccept_BlankNameAndNoZero_StoredAsNull()
    {
        // Arrange
        var reticle = new ReticleDefinition();
        var dialog = new EditTurretsDialog(reticle);
        dialog.ScaleNameBox.Text = "  ";
        dialog.AddMark(Mark("1", 0));

        // Act
        dialog.TryAccept();

        // Assert
        reticle.VerticalScale!.Name.Should().BeNull();
        reticle.VerticalScale.ZeroMark.Should().BeNull();
    }

    [AvaloniaFact]
    public void TryAccept_HorizontalScale_KeptAsItWas()
    {
        // Arrange
        var reticle = CreatePso1();
        var horizontal = new TurretScale("wind", null, new[] { Mark("0", 0) });
        reticle.HorizontalScale = horizontal;
        var dialog = new EditTurretsDialog(reticle);

        // Act
        dialog.TryAccept();

        // Assert
        reticle.HorizontalScale.Should().BeSameAs(horizontal);
    }

    [AvaloniaFact]
    public void TryAccept_DuplicateMarkNames_RefusedWithTheReason()
    {
        // Arrange
        var reticle = CreatePso1();
        var dialog = new EditTurretsDialog(reticle);
        dialog.AddMark(Mark("2", 0.9));

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeFalse();
        dialog.ProblemsText.IsVisible.Should().BeTrue();
        dialog.ProblemsText.Text.Should().Contain("\"2\"");
        reticle.VerticalScale!.Marks.Should().HaveCount(3);
    }

    [AvaloniaFact]
    public void TryAccept_NonPositiveClick_RefusedWithTheReason()
    {
        // Arrange
        var dialog = new EditTurretsDialog(CreatePso1());
        dialog.HorizontalClickControl.SetValue(new Measurement<AngularUnit>(0, AngularUnit.MOA));

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeFalse();
        dialog.ProblemsText.Text.Should().Contain("Horizontal click");
    }

    #endregion

    #region File round trip

    [AvaloniaFact]
    public void SavedTurrets_SurviveTheFile()
    {
        // Arrange
        var reticle = new ReticleDefinition
        {
            Name = "PSO-1",
            Size = new ReticlePosition(20, 20, AngularUnit.Thousand),
            Zero = new ReticlePosition(10, 10, AngularUnit.Thousand),
        };
        var dialog = new EditTurretsDialog(reticle);
        dialog.VerticalClickControl.SetValue(new Measurement<AngularUnit>(0.5, AngularUnit.Thousand));
        dialog.ScaleNameBox.Text = "Drum";
        dialog.AddMark(Mark("1", 0));
        dialog.AddMark(Mark("2", 0.6));
        dialog.ZeroMarkCombo.SelectedItem = "1";
        dialog.TryAccept().Should().BeTrue();
        var fileName = Path.Combine(Path.GetTempPath(), $"turrets-{System.Guid.NewGuid():N}.reticle");

        try
        {
            // Act
            BallisticXmlSerializer.SerializeToFile(reticle, fileName);
            var loaded = BallisticXmlDeserializer.ReadFromFile<ReticleDefinition>(fileName);

            // Assert
            loaded.VerticalClick.Should().Be(new Measurement<AngularUnit>(0.5, AngularUnit.Thousand));
            loaded.HorizontalClick.Should().BeNull();
            loaded.VerticalScale!.Name.Should().Be("Drum");
            loaded.VerticalScale.ZeroMark.Should().Be("1");
            loaded.VerticalScale.Marks.Select(m => m.Name).Should().Equal("1", "2");
            loaded.VerticalScale.Marks[1].Angle.Should().Be(new Measurement<AngularUnit>(0.6, AngularUnit.Thousand));
        }
        finally
        {
            File.Delete(fileName);
        }
    }

    #endregion
}
