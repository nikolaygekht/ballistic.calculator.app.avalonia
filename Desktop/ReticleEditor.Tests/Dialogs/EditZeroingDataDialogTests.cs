using System.IO;
using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Serialization;
using Gehtsoft.Measurements;
using ReticleEditor.Views.Dialogs;
using Xunit;

namespace ReticleEditor.Tests.Dialogs;

/// <summary>
/// The zeroing data a reticle carries since BallisticCalculator 1.1.14: sight height, zero distance, vertical
/// offset of the zero impact, ammunition and rifling. All of them are optional — an empty field is
/// <c>null</c> and is not written to the file — and the dialog writes into the reticle only on Save.
/// </summary>
public class EditZeroingDataDialogTests
{
    private static Ammunition CreateAmmunition() => new Ammunition(
        new Measurement<WeightUnit>(9.8, WeightUnit.Gram),
        new BallisticCoefficient(0.187, DragTableId.G7),
        new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond),
        new Measurement<DistanceUnit>(7.92, DistanceUnit.Millimeter),
        new Measurement<DistanceUnit>(35.3, DistanceUnit.Millimeter));

    private static ReticleDefinition CreateFullReticle() => new ReticleDefinition
    {
        Name = "PSO-1",
        SightHeight = new Measurement<DistanceUnit>(5.5, DistanceUnit.Centimeter),
        ZeroDistance = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
        VerticalOffset = new Measurement<DistanceUnit>(-2, DistanceUnit.Centimeter),
        Ammunition = CreateAmmunition(),
        Rifling = new Rifling(new Measurement<DistanceUnit>(240, DistanceUnit.Millimeter), TwistDirection.Right),
    };

    #region Populate

    [AvaloniaFact]
    public void Constructor_FullReticle_ControlsPopulated()
    {
        // Arrange
        var reticle = CreateFullReticle();

        // Act
        var dialog = new EditZeroingDataDialog(reticle);

        // Assert
        dialog.SightHeightControl.GetValue<DistanceUnit>().Should().Be(reticle.SightHeight);
        dialog.ZeroDistanceControl.GetValue<DistanceUnit>().Should().Be(reticle.ZeroDistance);
        dialog.VerticalOffsetControl.GetValue<DistanceUnit>().Should().Be(reticle.VerticalOffset);

        dialog.RiflingDirectionCombo.SelectedIndex.Should().Be(2);
        dialog.RiflingStepControl.GetValue<DistanceUnit>().Should().Be(reticle.Rifling!.RiflingStep);
        dialog.RiflingStepControl.IsEnabled.Should().BeTrue();

        dialog.AmmunitionCheckBox.IsChecked.Should().BeTrue();
        dialog.AmmoSubPanel.IsEnabled.Should().BeTrue();
        var ammo = dialog.AmmoSubPanel.Ammunition;
        ammo.Should().NotBeNull();
        ammo!.Weight.Should().Be(reticle.Ammunition!.Weight);
        ammo.BallisticCoefficient.Value.Should().Be(0.187);
        ammo.BallisticCoefficient.Table.Should().Be(DragTableId.G7);
        ammo.MuzzleVelocity.Should().Be(reticle.Ammunition.MuzzleVelocity);
        ammo.BulletDiameter.Should().Be(reticle.Ammunition.BulletDiameter);
        ammo.BulletLength.Should().Be(reticle.Ammunition.BulletLength);
    }

    [AvaloniaFact]
    public void Constructor_NoZeroingData_ControlsEmpty()
    {
        // Arrange
        var reticle = new ReticleDefinition { Name = "Duplex" };

        // Act
        var dialog = new EditZeroingDataDialog(reticle);

        // Assert
        dialog.SightHeightControl.IsEmpty.Should().BeTrue();
        dialog.ZeroDistanceControl.IsEmpty.Should().BeTrue();
        dialog.VerticalOffsetControl.IsEmpty.Should().BeTrue();

        dialog.RiflingDirectionCombo.SelectedIndex.Should().Be(0);
        dialog.RiflingStepControl.IsEmpty.Should().BeTrue();
        dialog.RiflingStepControl.IsEnabled.Should().BeFalse();

        dialog.AmmunitionCheckBox.IsChecked.Should().BeFalse();
        dialog.AmmoSubPanel.IsEnabled.Should().BeFalse();
        dialog.LoadAmmunitionButton.IsEnabled.Should().BeFalse();
    }

    #endregion

    #region Save

    [AvaloniaFact]
    public void Save_FilledControls_ReticleUpdated()
    {
        // Arrange
        var reticle = new ReticleDefinition { Name = "PSO-1" };
        var dialog = new EditZeroingDataDialog(reticle);

        // Act
        dialog.SightHeightControl.SetValue(new Measurement<DistanceUnit>(1.5, DistanceUnit.Inch));
        dialog.ZeroDistanceControl.SetValue(new Measurement<DistanceUnit>(300, DistanceUnit.Yard));
        dialog.VerticalOffsetControl.SetValue(new Measurement<DistanceUnit>(10, DistanceUnit.Centimeter));
        dialog.RiflingDirectionCombo.SelectedIndex = 1;
        dialog.RiflingStepControl.SetValue(new Measurement<DistanceUnit>(10, DistanceUnit.Inch));
        dialog.AmmunitionCheckBox.IsChecked = true;
        dialog.AmmoSubPanel.Ammunition = CreateAmmunition();

        // Assert — nothing reaches the reticle before Save
        reticle.SightHeight.Should().BeNull();
        reticle.Ammunition.Should().BeNull();

        dialog.Save();

        // Assert
        reticle.SightHeight.Should().Be(new Measurement<DistanceUnit>(1.5, DistanceUnit.Inch));
        reticle.ZeroDistance.Should().Be(new Measurement<DistanceUnit>(300, DistanceUnit.Yard));
        reticle.VerticalOffset.Should().Be(new Measurement<DistanceUnit>(10, DistanceUnit.Centimeter));
        reticle.Rifling.Should().NotBeNull();
        reticle.Rifling!.Direction.Should().Be(TwistDirection.Left);
        reticle.Rifling.RiflingStep.Should().Be(new Measurement<DistanceUnit>(10, DistanceUnit.Inch));
        reticle.Ammunition.Should().NotBeNull();
        reticle.Ammunition!.Weight.Should().Be(new Measurement<WeightUnit>(9.8, WeightUnit.Gram));
        reticle.Ammunition.MuzzleVelocity.Should().Be(new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond));
        reticle.Name.Should().Be("PSO-1");
    }

    [AvaloniaFact]
    public void Save_NegativeVerticalOffset_Kept()
    {
        // Arrange — a sight zeroed so the bullet hits below the aim point
        var reticle = new ReticleDefinition();
        var dialog = new EditZeroingDataDialog(reticle);

        // Act
        dialog.VerticalOffsetControl.SetValue(new Measurement<DistanceUnit>(-5, DistanceUnit.Centimeter));
        dialog.Save();

        // Assert
        reticle.VerticalOffset.Should().Be(new Measurement<DistanceUnit>(-5, DistanceUnit.Centimeter));
    }

    [AvaloniaFact]
    public void Save_ClearedControls_ValuesBecomeNull()
    {
        // Arrange
        var reticle = CreateFullReticle();
        var dialog = new EditZeroingDataDialog(reticle);

        // Act
        dialog.SightHeightControl.Value = null;
        dialog.ZeroDistanceControl.Value = null;
        dialog.VerticalOffsetControl.Value = null;
        dialog.RiflingDirectionCombo.SelectedIndex = 0;
        dialog.AmmunitionCheckBox.IsChecked = false;
        dialog.Save();

        // Assert
        reticle.SightHeight.Should().BeNull();
        reticle.ZeroDistance.Should().BeNull();
        reticle.VerticalOffset.Should().BeNull();
        reticle.Rifling.Should().BeNull();
        reticle.Ammunition.Should().BeNull();
    }

    [AvaloniaFact]
    public void Save_Unchanged_KeepsTheValues()
    {
        // Arrange
        var reticle = CreateFullReticle();
        var dialog = new EditZeroingDataDialog(reticle);

        // Act
        dialog.Save();

        // Assert
        reticle.SightHeight.Should().Be(new Measurement<DistanceUnit>(5.5, DistanceUnit.Centimeter));
        reticle.ZeroDistance.Should().Be(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
        reticle.VerticalOffset.Should().Be(new Measurement<DistanceUnit>(-2, DistanceUnit.Centimeter));
        reticle.Rifling!.Direction.Should().Be(TwistDirection.Right);
        reticle.Rifling.RiflingStep.Should().Be(new Measurement<DistanceUnit>(240, DistanceUnit.Millimeter));
        reticle.Ammunition!.BallisticCoefficient.Value.Should().Be(0.187);
        reticle.Ammunition.BulletLength.Should().Be(new Measurement<DistanceUnit>(35.3, DistanceUnit.Millimeter));
    }

    #endregion

    #region Problems

    [AvaloniaFact]
    public void Problems_CompleteOrEmpty_None()
    {
        new EditZeroingDataDialog(CreateFullReticle()).Problems().Should().BeEmpty();
        new EditZeroingDataDialog(new ReticleDefinition()).Problems().Should().BeEmpty();
    }

    [AvaloniaFact]
    public void Problems_AmmunitionTickedButIncomplete_Reported()
    {
        // Arrange — ticked with nothing filled: the panel reads null, and saving would silently drop the
        // ammunition the user meant to record
        var dialog = new EditZeroingDataDialog(new ReticleDefinition());
        dialog.AmmunitionCheckBox.IsChecked = true;

        // Act
        var problems = dialog.Problems();

        // Assert
        problems.Should().Contain(p => p.Contains("Muzzle velocity"));
        problems.Should().Contain(p => p.Contains("Bullet weight"));
    }

    [AvaloniaFact]
    public void Problems_RiflingDirectionWithoutTwist_Reported()
    {
        // Arrange
        var dialog = new EditZeroingDataDialog(new ReticleDefinition());
        dialog.RiflingDirectionCombo.SelectedIndex = 2;

        // Act & Assert
        dialog.Problems().Should().Contain(p => p.Contains("Twist rate"));
    }

    [AvaloniaFact]
    public void TryAccept_IncompleteAmmunition_KeepsTheReticleAndShowsWhy()
    {
        // Arrange — the reticle already has ammunition; the user clears the panel but leaves it ticked
        var reticle = CreateFullReticle();
        var dialog = new EditZeroingDataDialog(reticle);
        dialog.AmmoSubPanel.Clear();
        dialog.SightHeightControl.SetValue(new Measurement<DistanceUnit>(70, DistanceUnit.Millimeter));

        // Act
        var accepted = dialog.TryAccept();

        // Assert — nothing is written, not even the valid field
        accepted.Should().BeFalse();
        reticle.Ammunition.Should().NotBeNull();
        reticle.Ammunition!.MuzzleVelocity.Should().Be(new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond));
        reticle.SightHeight.Should().Be(new Measurement<DistanceUnit>(5.5, DistanceUnit.Centimeter));
        dialog.ProblemsText.IsVisible.Should().BeTrue();
        dialog.ProblemsText.Text.Should().Contain("Muzzle velocity");
    }

    [AvaloniaFact]
    public void TryAccept_ValidData_Saves()
    {
        // Arrange
        var reticle = new ReticleDefinition();
        var dialog = new EditZeroingDataDialog(reticle);
        dialog.ZeroDistanceControl.SetValue(new Measurement<DistanceUnit>(300, DistanceUnit.Meter));

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeTrue();
        reticle.ZeroDistance.Should().Be(new Measurement<DistanceUnit>(300, DistanceUnit.Meter));
        dialog.ProblemsText.IsVisible.Should().BeFalse();
        dialog.Changed.Should().BeTrue();
    }

    /// <summary>OK on a dialog the user only looked at must not mark the document modified.</summary>
    [AvaloniaFact]
    public void TryAccept_NothingEdited_NotChanged()
    {
        // Arrange
        var dialog = new EditZeroingDataDialog(CreateFullReticle());

        // Act
        var accepted = dialog.TryAccept();

        // Assert
        accepted.Should().BeTrue();
        dialog.Changed.Should().BeFalse();
    }

    [AvaloniaFact]
    public void TryAccept_AmmunitionEdited_Changed()
    {
        // Arrange
        var reticle = CreateFullReticle();
        var dialog = new EditZeroingDataDialog(reticle);
        dialog.AmmunitionCheckBox.IsChecked = false;

        // Act
        dialog.TryAccept();

        // Assert
        dialog.Changed.Should().BeTrue();
        reticle.Ammunition.Should().BeNull();
    }

    #endregion

    #region File round trip

    [AvaloniaFact]
    public void SavedData_SurvivesTheFile()
    {
        // Arrange
        var reticle = new ReticleDefinition
        {
            Name = "PSO-1",
            Size = new ReticlePosition(10, 10, AngularUnit.Mil),
            Zero = new ReticlePosition(5, 5, AngularUnit.Mil),
        };
        var dialog = new EditZeroingDataDialog(reticle);
        dialog.SightHeightControl.SetValue(new Measurement<DistanceUnit>(5.5, DistanceUnit.Centimeter));
        dialog.ZeroDistanceControl.SetValue(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
        dialog.VerticalOffsetControl.SetValue(new Measurement<DistanceUnit>(-2, DistanceUnit.Centimeter));
        dialog.RiflingDirectionCombo.SelectedIndex = 2;
        dialog.RiflingStepControl.SetValue(new Measurement<DistanceUnit>(240, DistanceUnit.Millimeter));
        dialog.AmmunitionCheckBox.IsChecked = true;
        dialog.AmmoSubPanel.Ammunition = CreateAmmunition();
        dialog.Save();

        // Act
        var copy = RoundTrip(reticle, out _);

        // Assert
        copy.SightHeight.Should().Be(new Measurement<DistanceUnit>(5.5, DistanceUnit.Centimeter));
        copy.ZeroDistance.Should().Be(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
        copy.VerticalOffset.Should().Be(new Measurement<DistanceUnit>(-2, DistanceUnit.Centimeter));
        copy.Rifling!.Direction.Should().Be(TwistDirection.Right);
        copy.Rifling.RiflingStep.Should().Be(new Measurement<DistanceUnit>(240, DistanceUnit.Millimeter));
        copy.Ammunition!.Weight.Should().Be(new Measurement<WeightUnit>(9.8, WeightUnit.Gram));
        copy.Ammunition.BallisticCoefficient.Table.Should().Be(DragTableId.G7);
        copy.Ammunition.BulletDiameter.Should().Be(new Measurement<DistanceUnit>(7.92, DistanceUnit.Millimeter));
    }

    [AvaloniaFact]
    public void ClearedData_IsNotWrittenToTheFile()
    {
        // Arrange
        var reticle = CreateFullReticle();
        reticle.Size = new ReticlePosition(10, 10, AngularUnit.Mil);
        reticle.Zero = new ReticlePosition(5, 5, AngularUnit.Mil);
        var dialog = new EditZeroingDataDialog(reticle);
        dialog.SightHeightControl.Value = null;
        dialog.ZeroDistanceControl.Value = null;
        dialog.VerticalOffsetControl.Value = null;
        dialog.RiflingDirectionCombo.SelectedIndex = 0;
        dialog.AmmunitionCheckBox.IsChecked = false;
        dialog.Save();

        // Act
        RoundTrip(reticle, out var xml);

        // Assert
        xml.Should().NotContain("sight-height");
        xml.Should().NotContain("zero-distance");
        xml.Should().NotContain("vertical-offset");
        xml.Should().NotContain("<ammunition");
        xml.Should().NotContain("<rifling");
    }

    private static ReticleDefinition RoundTrip(ReticleDefinition reticle, out string xml)
    {
        var path = Path.Combine(Path.GetTempPath(), $"zeroing-{System.Guid.NewGuid():N}.reticle");
        try
        {
            BallisticXmlSerializer.SerializeToFile(reticle, path);
            xml = File.ReadAllText(path);
            return BallisticXmlDeserializer.ReadFromFile<ReticleDefinition>(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    #endregion
}
