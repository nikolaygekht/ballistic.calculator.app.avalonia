using System.IO;
using Avalonia.Headless.XUnit;
using AwesomeAssertions;
using BallisticCalculator.Panels.Panels;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Serialization;
using BallisticCalculator.Types;
using Gehtsoft.Measurements;
using Xunit;

namespace BallisticCalculator.Panels.Tests.Panels;

/// <summary>
/// The trajectory window shows the very reticle object the shot carries, and the shot saves it. Drawing it with
/// every overlay and in every unit must leave it exactly as it was, or the saved file would change behind the
/// user's back.
/// </summary>
public class ReticlePanelShotReticleTests
{
    private static string Xml(ReticleDefinition reticle)
    {
        var root = new BallisticXmlSerializer().Serialize(reticle);
        root.OwnerDocument!.AppendChild(root);
        return root.OuterXml;
    }

    [AvaloniaFact]
    public void ShowingTheShotsReticle_DoesNotChangeIt()
    {
        // Arrange
        ReticleDefinition reticle;
        using (var fs = File.OpenRead(Path.Combine(DataFolders.Reticles, "pso-1.reticle")))
            reticle = fs.BallisticXmlDeserialize<ReticleDefinition>();
        var before = Xml(reticle);

        var shot = new ShotData
        {
            Ammunition = new AmmunitionLibraryEntry { Name = "LPS", Ammunition = reticle.Ammunition },
            Weapon = new Rifle(
                new Sight(reticle.SightHeight!.Value, reticle.VerticalClick!.Value, reticle.HorizontalClick!.Value),
                new ZeroingParameters(reticle.ZeroDistance!.Value, null, null)),
            Zeroing = new ZeroingData { Distance = reticle.ZeroDistance },
            Atmosphere = new Atmosphere(),
            Parameters = new ShotParameters
            {
                MaximumDistance = new Measurement<DistanceUnit>(1000, DistanceUnit.Meter),
                Step = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
            },
            Reticle = reticle,
        };
        var panel = new ReticlePanel();

        // Act
        panel.Reticle = reticle;
        panel.ShotData = shot;
        panel.FineTrajectory = ShotTrajectoryCalculator.CalculateFine(shot);
        panel.RadioFarBdc.IsChecked = true;
        panel.RadioNearBdc.IsChecked = true;
        panel.RadioTarget.IsChecked = true;
        panel.MovingTargetCheck.IsChecked = true;
        panel.MeasurementSystem = MeasurementSystem.Imperial;
        panel.AngularUnits = AngularUnit.MOA;
        panel.RadioNone.IsChecked = true;

        // Assert
        panel.FineTrajectory.Should().NotBeNull();
        Xml(reticle).Should().Be(before);
    }
}
