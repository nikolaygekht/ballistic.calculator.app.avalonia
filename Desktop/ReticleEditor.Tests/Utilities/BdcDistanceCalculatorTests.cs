using AwesomeAssertions;
using BallisticCalculator;
using BallisticCalculator.Reticle.Data;
using Gehtsoft.Measurements;
using ReticleEditor.Utilities;

namespace ReticleEditor.Tests.Utilities;

/// <summary>
/// The distances the editor prints beside each BDC mark come from the reticle's own zeroing data
/// (BallisticCalculator 1.1.14) in a standard atmosphere. The reference is the shipped ACOG TA31: M855 from a
/// 20 in barrel, 2.4 in sight height, 100 m zero; its chevrons are Trijicon's 300-800 m holds.
/// </summary>
public class BdcDistanceCalculatorTests
{
    private static ReticleDefinition CreateTa31()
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
                new Measurement<VelocityUnit>(3050, VelocityUnit.FeetPerSecond),
                new Measurement<DistanceUnit>(0.224, DistanceUnit.Inch),
                new Measurement<DistanceUnit>(0.92, DistanceUnit.Inch)),
        };
        reticle.BulletDropCompensator.Add(Mark(-4.073));
        reticle.BulletDropCompensator.Add(Mark(-33.188));
        return reticle;
    }

    private static ReticleBulletDropCompensatorPoint Mark(double moa) => new ReticleBulletDropCompensatorPoint
    {
        Position = new ReticlePosition(0, moa, AngularUnit.MOA),
        TextOffset = new Measurement<AngularUnit>(3.2, AngularUnit.MOA),
        TextHeight = new Measurement<AngularUnit>(1.4, AngularUnit.MOA),
    };

    [Fact]
    public void Calculate_Ta31_MarksLandOnTheirRanges()
    {
        // Arrange
        var reticle = CreateTa31();

        // Act
        var result = BdcDistanceCalculator.Calculate(reticle);

        // Assert
        result.Problem.Should().BeNull();
        result.DistanceOf(reticle.BulletDropCompensator[0])!.Value.In(DistanceUnit.Meter).Should().BeApproximately(300, 5);
        result.DistanceOf(reticle.BulletDropCompensator[1])!.Value.In(DistanceUnit.Meter).Should().BeApproximately(800, 10);
    }

    [Fact]
    public void Calculate_DistanceIsInTheUnitOfTheZeroDistance()
    {
        // Arrange
        var reticle = CreateTa31();
        reticle.ZeroDistance = new Measurement<DistanceUnit>(100, DistanceUnit.Yard);

        // Act
        var result = BdcDistanceCalculator.Calculate(reticle);

        // Assert
        result.DistanceOf(reticle.BulletDropCompensator[0])!.Value.Unit.Should().Be(DistanceUnit.Yard);
    }

    [Fact]
    public void Calculate_MarkBeyondTheTrajectory_HasNoDistance()
    {
        // Arrange
        var reticle = CreateTa31();
        var unreachable = Mark(-5000);
        reticle.BulletDropCompensator.Add(unreachable);

        // Act
        var result = BdcDistanceCalculator.Calculate(reticle);

        // Assert
        result.Problem.Should().BeNull();
        result.DistanceOf(unreachable).Should().BeNull();
    }

    [Fact]
    public void Calculate_NoAmmunition_ReportsTheProblem()
    {
        // Arrange
        var reticle = CreateTa31();
        reticle.Ammunition = null;

        // Act
        var result = BdcDistanceCalculator.Calculate(reticle);

        // Assert
        result.Problem.Should().Contain("ammunition");
        result.DistanceOf(reticle.BulletDropCompensator[0]).Should().BeNull();
    }

    [Fact]
    public void Calculate_NoZeroDistance_ReportsTheProblem()
    {
        // Arrange
        var reticle = CreateTa31();
        reticle.ZeroDistance = null;

        // Act
        var result = BdcDistanceCalculator.Calculate(reticle);

        // Assert
        result.Problem.Should().Contain("zero distance");
    }

    [Fact]
    public void Calculate_NoSightHeight_ReportsTheProblem()
    {
        // Arrange
        var reticle = CreateTa31();
        reticle.SightHeight = null;

        // Act
        var result = BdcDistanceCalculator.Calculate(reticle);

        // Assert
        result.Problem.Should().Contain("sight height");
    }

    [Fact]
    public void Calculate_ZeroOutOfReach_ReportsTheProblem()
    {
        // Arrange
        var reticle = CreateTa31();
        reticle.ZeroDistance = new Measurement<DistanceUnit>(5000, DistanceUnit.Meter);

        // Act
        var result = BdcDistanceCalculator.Calculate(reticle);

        // Assert
        result.Problem.Should().NotBeNull();
        result.DistanceOf(reticle.BulletDropCompensator[0]).Should().BeNull();
    }

    [Fact]
    public void Format_RoundsToWholeUnits()
    {
        // Act
        var text = BdcDistanceCalculator.Format(new Measurement<DistanceUnit>(302.4, DistanceUnit.Meter));

        // Assert
        text.Should().Be("302 m");
    }
}
