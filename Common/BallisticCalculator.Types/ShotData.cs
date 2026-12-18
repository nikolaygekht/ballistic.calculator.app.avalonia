using BallisticCalculator;
using BallisticCalculator.Reticle.Data;
using Gehtsoft.Measurements;

namespace BallisticCalculator.Types;

public class ShotData
{
    public AmmunitionLibraryEntry? Ammunition { get; set; }
    public Rifle? Weapon { get; set; }
    public Atmosphere? Atmosphere { get; set; }
    public Wind[]? Winds { get; set; }
    public ShotParameters? Parameters { get; set; }

    /// <summary>
    /// All zeroing-related inputs (distance, zero ammo/atmosphere, impact offsets, zeroing wind and
    /// shot angle). <see cref="Weapon"/> carries only sight + rifling; the zero is built from this.
    /// </summary>
    public ZeroingData? Zeroing { get; set; }

    /// <summary>
    /// The reticle the shot is set up with, kept whole (not as a file path). Picking it filled the sight
    /// height and click values on the Rifle tab; <see cref="Weapon"/>'s sight stays the source of those for
    /// the calculation. Its custom vertical turret scale offers the marks on the Parameters tab, and the
    /// trajectory window opens with it.
    /// </summary>
    public ReticleDefinition? Reticle { get; set; }
}
