using BallisticCalculator;
using BallisticCalculator.Controls.Controllers;
using BallisticCalculator.Reticle.Data;
using Gehtsoft.Measurements;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ReticleEditor.Utilities;

/// <summary>
/// Where each BDC mark of a reticle lands, computed from the reticle's own zeroing data (sight height, zero
/// distance, vertical offset, ammunition, rifling) in the ICAO standard atmosphere at sea level, with no wind.
/// The crossing is found the way the calculator's reticle view labels its marks
/// (<see cref="TrajectoryToReticleCalculator"/>, the far crossing), so the editor shows the same numbers.
/// </summary>
public static class BdcDistanceCalculator
{
    /// <summary>The result: a distance per mark, or the reason there are none.</summary>
    public sealed class Result
    {
        private readonly Dictionary<ReticleBulletDropCompensatorPoint, Measurement<DistanceUnit>> _distances;

        internal Result(string? problem, Dictionary<ReticleBulletDropCompensatorPoint, Measurement<DistanceUnit>>? distances = null)
        {
            Problem = problem;
            _distances = distances ?? new Dictionary<ReticleBulletDropCompensatorPoint, Measurement<DistanceUnit>>(ReferenceEqualityComparer.Instance);
        }

        /// <summary>Why no distances could be computed, or null when they were.</summary>
        public string? Problem { get; }

        /// <summary>The range the mark lands on, or null when the trajectory never crosses it.</summary>
        public Measurement<DistanceUnit>? DistanceOf(ReticleBulletDropCompensatorPoint point)
            => _distances.TryGetValue(point, out var distance) ? distance : null;
    }

    /// <summary>Same as the fine trajectory the calculator labels reticles from.</summary>
    private static readonly Measurement<DistanceUnit> Step = new(2.5, DistanceUnit.Meter);
    private static readonly Measurement<DistanceUnit> MaximumDistance = new(3000, DistanceUnit.Meter);

    /// <summary>The zeroing data the calculation needs and the reticle lacks; empty when it can be done.</summary>
    public static IReadOnlyList<string> MissingData(ReticleDefinition reticle)
    {
        var missing = new List<string>();
        if (reticle.Ammunition == null)
            missing.Add("ammunition");
        if (reticle.ZeroDistance == null)
            missing.Add("zero distance");
        if (reticle.SightHeight == null)
            missing.Add("sight height");
        return missing;
    }

    /// <summary>Why the distances cannot be calculated, as a sentence, or null when they can.</summary>
    public static string? MissingDataText(ReticleDefinition reticle)
    {
        var missing = MissingData(reticle);
        return missing.Count == 0 ? null : $"BDC distances need the {string.Join(", ", missing)} (Zeroing Parameters...)";
    }

    public static Result Calculate(ReticleDefinition reticle)
    {
        var missingText = MissingDataText(reticle);
        if (missingText != null)
            return new Result(missingText);

        var zeroDistance = reticle.ZeroDistance!.Value;
        var ammunition = reticle.Ammunition!;
        var zero = new ZeroingParameters(zeroDistance, null, null) { VerticalOffset = reticle.VerticalOffset };
        var rifle = new Rifle(
            new Sight(reticle.SightHeight!.Value, Measurement<AngularUnit>.ZERO, Measurement<AngularUnit>.ZERO),
            zero, reticle.Rifling);
        var atmosphere = new Atmosphere();
        var calculator = new TrajectoryCalculator();

        TrajectoryPoint[] trajectory;
        try
        {
            var shot = new ShotParameters { Step = Step, MaximumDistance = MaximumDistance };
            shot.Apply(calculator.CalculateZeroParameters(ammunition, atmosphere, rifle, zero));
            // The run pads the array with nulls when it stops early (subsonic or steep).
            trajectory = calculator.Calculate(ammunition, rifle, atmosphere, shot).Where(p => p != null).ToArray();
        }
        catch (ZeroRangeCantBeReachedException)
        {
            return new Result("BDC distances: the ammunition cannot reach the zero distance");
        }
        catch (TrajectoryCannotBeCalculatedException)
        {
            return new Result("BDC distances: the ammunition data cannot produce a trajectory");
        }

        var crossings = new TrajectoryToReticleCalculator(trajectory, reticle.BulletDropCompensator, zeroDistance);
        crossings.UpdatePoints();

        var distances = new Dictionary<ReticleBulletDropCompensatorPoint, Measurement<DistanceUnit>>(ReferenceEqualityComparer.Instance);
        foreach (var point in crossings.Points)
        {
            if (point.Location == TrajectoryToReticleCalculator.PointLocation.Far && !distances.ContainsKey(point.BDCPoint))
                distances[point.BDCPoint] = point.Distance.To(zeroDistance.Unit);
        }
        return new Result(null, distances);
    }

    /// <summary>A distance as the label shows it: whole units and the unit's short name, e.g. "302 m".</summary>
    public static string Format(Measurement<DistanceUnit> distance)
    {
        var name = Measurement<DistanceUnit>.GetUnitNames().FirstOrDefault(n => n.Item1.Equals(distance.Unit))?.Item2
                   ?? distance.Unit.ToString();
        return $"{distance.Value.ToString("0", CultureInfo.InvariantCulture)} {name}";
    }
}
