using System.Linq;
using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator.Panels.Panels;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Types;
using Gehtsoft.Measurements;
using Xunit;

namespace BallisticCalculator.Panels.Tests.Panels;

/// <summary>
/// When the reticle has a custom vertical turret scale (e.g. the PSO-1 range drum), the Parameters tab offers its
/// marks; picking one dials the clicks it stands for, and dialled clicks that match a mark show that mark.
/// </summary>
public class ParametersPanelTurretTests
{
    private static Measurement<AngularUnit> Ths(double value) => new(value, AngularUnit.Thousand);

    /// <summary>A PSO-1-like drum: zero at mark 1, marks 1..4.</summary>
    private static ReticleDefinition Drum() => new()
    {
        Name = "Drum",
        VerticalScale = new TurretScale("Range drum", "1", new[]
        {
            new TurretMark("1", Ths(0)),
            new TurretMark("2", Ths(0.5)),
            new TurretMark("3", Ths(1.5)),
            new TurretMark("4", Ths(2.5)),
        }),
    };

    private static (ParametersPanel Parameters, RiflePanel Rifle) CreatePanels(ReticleDefinition? reticle, double clickThs = 0.5)
    {
        var rifle = new RiflePanel
        {
            Sight = new Sight(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter), Ths(clickThs), Ths(clickThs)),
            Reticle = reticle,
        };
        var parameters = new ParametersPanel { RiflePanel = rifle };
        return (parameters, rifle);
    }

    [AvaloniaFact]
    public void NoReticle_NoTurretRow()
    {
        // Act
        var (panel, _) = CreatePanels(null);

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void ReticleWithoutScale_NoTurretRow()
    {
        // Act
        var (panel, _) = CreatePanels(new ReticleDefinition { Name = "Plain" });

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void ReticleWithScale_ListsTheMarks()
    {
        // Act
        var (panel, _) = CreatePanels(Drum());

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeTrue();
        panel.TurretMarkCombo.IsEnabled.Should().BeTrue();
        panel.TurretMarkCombo.Items.Cast<string>().Should().Equal("(none)", "1", "2", "3", "4");
        panel.TurretMarkCombo.SelectedIndex.Should().Be(1, "no clicks dialled is the zero mark");
    }

    [AvaloniaFact]
    public void PickMark_DialsItsClicks()
    {
        // Arrange
        var (panel, _) = CreatePanels(Drum());
        panel.Parameters = new ShotParameters
        {
            MaximumDistance = new Measurement<DistanceUnit>(1000, DistanceUnit.Meter),
            Step = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
        };

        // Act
        panel.TurretMarkCombo.SelectedIndex = 4; // mark "4" = 2.5 ths over the zero mark

        // Assert
        panel.VClicksControl.Value.Should().Be(5m);
        panel.Parameters!.ShotDropAdjustment!.Value.In(AngularUnit.Thousand).Should().BeApproximately(2.5, 1e-9);
    }

    [AvaloniaFact]
    public void PickMark_RoundsToWholeClicks()
    {
        // Arrange: 1 ths clicks; mark "2" is 0.5 ths, mark "3" 1.5 ths
        var (panel, _) = CreatePanels(Drum(), clickThs: 1);

        // Act
        panel.TurretMarkCombo.SelectedIndex = 3;

        // Assert
        panel.VClicksControl.Value.Should().Be(2m, "1.5 clicks rounds away from zero");
    }

    [AvaloniaFact]
    public void PickMark_AdjustmentInAnotherUnit_Converts()
    {
        // Arrange: marks in thousandths, clicks in MOA
        var (panel, rifle) = CreatePanels(Drum());
        rifle.Sight = new Sight(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter),
            new Measurement<AngularUnit>(0.25, AngularUnit.MOA), new Measurement<AngularUnit>(0.25, AngularUnit.MOA));

        // Act
        panel.TurretMarkCombo.SelectedIndex = 4; // 2.5 ths (1/6000 turn) = 9 MOA = 36 clicks

        // Assert
        panel.VClicksControl.Value.Should().Be(36m);
    }

    [AvaloniaFact]
    public void DialledClicks_ShowTheMatchingMark()
    {
        // Arrange
        var (panel, _) = CreatePanels(Drum());

        // Act
        panel.VClicksControl.Value = 3m; // 1.5 ths = mark "3"

        // Assert
        panel.TurretMarkCombo.SelectedIndex.Should().Be(3);
    }

    [AvaloniaFact]
    public void DialledClicks_BetweenMarks_ShowNone()
    {
        // Arrange
        var (panel, _) = CreatePanels(Drum());

        // Act
        panel.VClicksControl.Value = 2m; // 1 ths, between marks "2" and "3"

        // Assert
        panel.TurretMarkCombo.SelectedIndex.Should().Be(0);
        panel.VClicksControl.Value.Should().Be(2m, "showing (none) must not change the clicks");
    }

    [AvaloniaFact]
    public void LoadedParameters_ShowTheMatchingMark()
    {
        // Arrange
        var (panel, _) = CreatePanels(Drum());

        // Act
        panel.Parameters = new ShotParameters
        {
            MaximumDistance = new Measurement<DistanceUnit>(1000, DistanceUnit.Meter),
            Step = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
            ShotDropAdjustment = Ths(2.5),
        };

        // Assert
        panel.TurretMarkCombo.SelectedIndex.Should().Be(4);
    }

    [AvaloniaFact]
    public void ReticleChanges_RefreshTheRow()
    {
        // Arrange
        var (panel, rifle) = CreatePanels(null);

        // Act
        rifle.Reticle = Drum();

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeTrue();

        // Act
        rifle.Reticle = null;

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void RiflePanelAssignedAfterReticle_ShowsTheRow()
    {
        // Arrange
        var rifle = new RiflePanel { Reticle = Drum() };
        var panel = new ParametersPanel();

        // Act
        panel.RiflePanel = rifle;

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public void NoClickSize_MarksDisabled()
    {
        // Arrange
        var rifle = new RiflePanel { Reticle = Drum() };

        // Act
        var panel = new ParametersPanel { RiflePanel = rifle };

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeTrue();
        panel.TurretMarkCombo.IsEnabled.Should().BeFalse();
    }

    [AvaloniaFact]
    public void ClickSizeEntered_EnablesTheMarks()
    {
        // Arrange
        var rifle = new RiflePanel { Reticle = Drum() };
        var panel = new ParametersPanel { RiflePanel = rifle };

        // Act
        rifle.Sight = new Sight(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter), Ths(0.5), Ths(0.5));

        // Assert
        panel.TurretMarkCombo.IsEnabled.Should().BeTrue();
    }

    [AvaloniaFact]
    public void ZeroMarkMissing_NoTurretRow()
    {
        // Arrange: a scale whose zero mark names no mark cannot say what any mark means
        var reticle = Drum();
        reticle.VerticalScale!.ZeroMark = "0";

        // Act
        var (panel, _) = CreatePanels(reticle);

        // Assert
        panel.TurretMarkRow.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void TwoMarksOnTheSameClick_ThePickedOneStays()
    {
        // Arrange: on 1 ths clicks marks "A" (0.9) and "B" (1.1) both round to 1 click
        var reticle = new ReticleDefinition
        {
            Name = "Close marks",
            VerticalScale = new TurretScale("Close", null, new[]
            {
                new TurretMark("A", Ths(0.9)),
                new TurretMark("B", Ths(1.1)),
            }),
        };
        var (panel, _) = CreatePanels(reticle, clickThs: 1);

        // Act
        panel.TurretMarkCombo.SelectedIndex = 2;

        // Assert
        panel.VClicksControl.Value.Should().Be(1m);
        panel.TurretMarkCombo.SelectedIndex.Should().Be(2);
    }

    [AvaloniaFact]
    public void LargeAdjustment_IsNotClamped()
    {
        // Arrange: 15 ths on a 0.025 ths click is 600 clicks
        var reticle = new ReticleDefinition
        {
            Name = "Fine",
            VerticalScale = new TurretScale("Fine", null, new[] { new TurretMark("15", Ths(15)) }),
        };
        var (panel, _) = CreatePanels(reticle, clickThs: 0.025);

        // Act
        panel.TurretMarkCombo.SelectedIndex = 1;

        // Assert
        panel.VClicksControl.Value.Should().Be(600m);
    }
}
