using Gehtsoft.Measurements;

namespace BallisticCalculator.Types;

/// <summary>
/// What an empty tab stands for when the user accepts "Use default values?". Kept in one place: the shot
/// dialog fills an empty range and step from here, and the calculation falls back to the same values.
/// </summary>
public static class ShotDefaults
{
    /// <summary>1000 yd or 1000 m.</summary>
    public static Measurement<DistanceUnit> MaximumDistance(MeasurementSystem system)
        => new(1000, DistanceUnit(system));

    /// <summary>100 yd or 100 m.</summary>
    public static Measurement<DistanceUnit> Step(MeasurementSystem system)
        => new(100, DistanceUnit(system));

    /// <summary>3 in, whatever the measurement system.</summary>
    public static Measurement<DistanceUnit> SightHeight => new(3, Gehtsoft.Measurements.DistanceUnit.Inch);

    /// <summary>100 yd or 100 m.</summary>
    public static Measurement<DistanceUnit> ZeroDistance(MeasurementSystem system)
        => new(100, DistanceUnit(system));

    private static DistanceUnit DistanceUnit(MeasurementSystem system)
        => system == MeasurementSystem.Imperial ? Gehtsoft.Measurements.DistanceUnit.Yard : Gehtsoft.Measurements.DistanceUnit.Meter;
}
