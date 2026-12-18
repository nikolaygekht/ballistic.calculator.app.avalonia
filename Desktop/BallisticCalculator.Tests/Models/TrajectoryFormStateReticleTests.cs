using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using AwesomeAssertions;
using BallisticCalculator.Models;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Serialization;
using BallisticCalculator.Types;
using Gehtsoft.Measurements;

namespace BallisticCalculator.Tests.Models;

/// <summary>
/// The shot carries the reticle it was set up with, stored whole in the trajectory file (not as a path to a
/// <c>.reticle</c> file, which can move or change): drawing, BDC, zeroing data and turrets all survive.
/// </summary>
public class TrajectoryFormStateReticleTests
{
    private static ReticleDefinition CreateReticle()
    {
        var reticle = new ReticleDefinition
        {
            Name = "PSO-1",
            Description = "PSO-1 in thousandths",
            Size = new ReticlePosition(79, 79, AngularUnit.Thousand),
            Zero = new ReticlePosition(39.5, 39.5, AngularUnit.Thousand),
            SightHeight = new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter),
            ZeroDistance = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
            Ammunition = new Ammunition(new Measurement<WeightUnit>(9.6, WeightUnit.Gram),
                new BallisticCoefficient(0.4, DragTableId.G1), new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond)),
            Rifling = new Rifling(new Measurement<DistanceUnit>(320, DistanceUnit.Millimeter), TwistDirection.Right),
            VerticalClick = new Measurement<AngularUnit>(0.5, AngularUnit.Thousand),
            HorizontalClick = new Measurement<AngularUnit>(0.5, AngularUnit.Thousand),
            VerticalScale = new TurretScale("Range drum", "1", new[]
            {
                new TurretMark("1", new Measurement<AngularUnit>(0, AngularUnit.Thousand)),
                new TurretMark("10", new Measurement<AngularUnit>(15, AngularUnit.Thousand)),
            }),
        };
        reticle.Elements.Add(new ReticleLine
        {
            Start = new ReticlePosition(-10, 0, AngularUnit.Thousand),
            End = new ReticlePosition(10, 0, AngularUnit.Thousand),
        });
        reticle.BulletDropCompensator.Add(new ReticleBulletDropCompensatorPoint
        {
            Position = new ReticlePosition(0, -3.162, AngularUnit.Thousand),
            TextOffset = new Measurement<AngularUnit>(1, AngularUnit.Thousand),
            TextHeight = new Measurement<AngularUnit>(1, AngularUnit.Thousand),
        });
        return reticle;
    }

    private static ShotData CreateShot(ReticleDefinition? reticle) => new ShotData
    {
        Ammunition = new AmmunitionLibraryEntry
        {
            Name = "LPS",
            Ammunition = new Ammunition(new Measurement<WeightUnit>(9.6, WeightUnit.Gram),
                new BallisticCoefficient(0.4, DragTableId.G1), new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond)),
        },
        Weapon = new Rifle(
            new Sight(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter),
                      new Measurement<AngularUnit>(0.5, AngularUnit.Thousand),
                      new Measurement<AngularUnit>(0.5, AngularUnit.Thousand)),
            new ZeroingParameters(new Measurement<DistanceUnit>(100, DistanceUnit.Meter), null, null)),
        Zeroing = new ZeroingData { Distance = new Measurement<DistanceUnit>(100, DistanceUnit.Meter) },
        Atmosphere = new Atmosphere(),
        Parameters = new ShotParameters
        {
            MaximumDistance = new Measurement<DistanceUnit>(1000, DistanceUnit.Meter),
            Step = new Measurement<DistanceUnit>(100, DistanceUnit.Meter),
        },
        Reticle = reticle,
    };

    /// <summary>Saves and reads back the way the main window does.</summary>
    private static ShotData? RoundTrip(ShotData shot)
    {
        var state = new TrajectoryFormState
        {
            ShotData = TrajectoryFormShotData.FromShotData(shot),
            MeasurementSystem = MeasurementSystem.Metric,
            AngularUnits = AngularUnit.Thousand,
        };
        var root = new BallisticXmlSerializer().Serialize(state);
        var document = root.OwnerDocument!;
        document.AppendChild(root);

        var reread = new XmlDocument();
        reread.LoadXml(document.OuterXml);
        return new BallisticXmlDeserializer().Deserialize<TrajectoryFormState>(reread.DocumentElement!).ShotData?.ToShotData();
    }

    [Fact]
    public void Reticle_SurvivesTheFile()
    {
        // Act
        var loaded = RoundTrip(CreateShot(CreateReticle()));

        // Assert
        var reticle = loaded!.Reticle!;
        reticle.Name.Should().Be("PSO-1");
        reticle.Description.Should().Be("PSO-1 in thousandths");
        reticle.Size.X.Should().Be(new Measurement<AngularUnit>(79, AngularUnit.Thousand));
        reticle.Elements.Should().ContainSingle().Which.Should().BeOfType<ReticleLine>();
        reticle.BulletDropCompensator.Should().ContainSingle()
            .Which.Position.Y.Should().Be(new Measurement<AngularUnit>(-3.162, AngularUnit.Thousand));
        reticle.SightHeight.Should().Be(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter));
        reticle.ZeroDistance.Should().Be(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
        reticle.Ammunition!.MuzzleVelocity.Should().Be(new Measurement<VelocityUnit>(830, VelocityUnit.MetersPerSecond));
        reticle.Rifling!.RiflingStep.Should().Be(new Measurement<DistanceUnit>(320, DistanceUnit.Millimeter));
        reticle.VerticalClick.Should().Be(new Measurement<AngularUnit>(0.5, AngularUnit.Thousand));
        reticle.VerticalScale!.ZeroMark.Should().Be("1");
        reticle.VerticalScale.Marks.Select(m => m.Name).Should().Equal("1", "10");
    }

    [Fact]
    public void Reticle_DoesNotDisturbTheRestOfTheShot()
    {
        // Act
        var loaded = RoundTrip(CreateShot(CreateReticle()));

        // Assert
        loaded!.Ammunition!.Name.Should().Be("LPS");
        loaded.Weapon!.Sight.SightHeight.Should().Be(new Measurement<DistanceUnit>(65, DistanceUnit.Millimeter));
        loaded.Zeroing!.Distance.Should().Be(new Measurement<DistanceUnit>(100, DistanceUnit.Meter));
        loaded.Parameters!.MaximumDistance.Should().Be(new Measurement<DistanceUnit>(1000, DistanceUnit.Meter));
    }

    [Fact]
    public void NoReticle_StaysNull()
    {
        // Act
        var loaded = RoundTrip(CreateShot(null));

        // Assert
        loaded!.Reticle.Should().BeNull();
        loaded.Ammunition!.Name.Should().Be("LPS");
    }

    /// <summary>Files written before the reticle was stored have no such element and still load.</summary>
    [Fact]
    public void FileWithoutReticleElement_Loads()
    {
        // Arrange
        var shot = CreateShot(null);
        var state = new TrajectoryFormState { ShotData = TrajectoryFormShotData.FromShotData(shot) };
        var root = new BallisticXmlSerializer().Serialize(state);
        root.OwnerDocument!.AppendChild(root);
        root.OuterXml.Should().NotContain("<reticle");

        // Act
        var loaded = new BallisticXmlDeserializer().Deserialize<TrajectoryFormState>(root).ShotData!.ToShotData();

        // Assert
        loaded.Reticle.Should().BeNull();
    }

    /// <summary>Every shipped reticle, paths, text, circles, BDC and turrets included, comes back unchanged.</summary>
    [Theory]
    [MemberData(nameof(ShippedReticles))]
    public void ShippedReticle_SurvivesTheFile(string file)
    {
        // Arrange
        ReticleDefinition reticle;
        using (var fs = File.OpenRead(Path.Combine(DataFolders.Reticles, file)))
            reticle = fs.BallisticXmlDeserialize<ReticleDefinition>();
        var before = Xml(reticle);

        // Act
        var loaded = RoundTrip(CreateShot(reticle));

        // Assert
        Xml(loaded!.Reticle!).Should().Be(before);
    }

    public static IEnumerable<object[]> ShippedReticles()
        => Directory.GetFiles(DataFolders.Reticles, "*.reticle").Select(f => new object[] { Path.GetFileName(f) });

    private static string Xml(ReticleDefinition reticle)
    {
        var root = new BallisticXmlSerializer().Serialize(reticle);
        root.OwnerDocument!.AppendChild(root);
        return root.OuterXml;
    }
}
