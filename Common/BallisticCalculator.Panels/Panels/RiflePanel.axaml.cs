using Avalonia.Controls;
using Avalonia.Interactivity;
using BallisticCalculator;
using BallisticCalculator.Panels.Services;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Serialization;
using BallisticCalculator.Types;
using Gehtsoft.Measurements;
using System;
using System.IO;

namespace BallisticCalculator.Panels.Panels;

/// <summary>
/// Rifle inputs: the reticle of the scope, the sight (height + H/V clicks) and the barrel rifling (twist
/// step + direction). Zero distance, impact offsets and the zeroing conditions live on the separate Zero panel.
/// Picking a reticle ("Select Reticle...") fills the sight height and click values it carries and raises
/// <see cref="ReticleSelected"/>, so the host can offer the reticle's zeroing data; barrel presets from
/// <see cref="BallisticDictionary"/> prefill the rifling. The sight presets are kept in the dictionary but no
/// longer offered.
/// </summary>
public partial class RiflePanel : UserControl
{
    private MeasurementSystem _measurementSystem = MeasurementSystem.Metric;
    private BallisticDictionary _dictionary = BallisticDictionary.Empty;
    private bool _applyingPreset;
    private ReticleDefinition? _reticle;

    // The preset currently reflected by the fields; the combo reverts to "(select)" only once a
    // field no longer matches its preset (i.e. the user edited it), not merely because a field
    // raised a change while the preset was being applied.
    private BarrelDictionaryEntry? _barrelPreset;

    public RiflePanel()
    {
        InitializeComponent();
        InitializeControls();
        LoadDictionary();
        WireEvents();
        ApplyMeasurementSystem();
    }

    #region Properties

    public bool ConvertOnSystemChange { get; set; }

    public MeasurementSystem MeasurementSystem
    {
        get => _measurementSystem;
        set
        {
            if (_measurementSystem == value) return;
            _measurementSystem = value;
            ApplyMeasurementSystem();
        }
    }

    public bool IsEmpty => SightHeightControl.IsEmpty;

    /// <summary>Used by "Select Reticle..." to pick the reticle file.</summary>
    public IFileDialogService? FileDialogService { get; set; }

    /// <summary>
    /// The reticle of the scope, or null. Setting it only attaches it (restoring a saved shot must not
    /// overwrite fields edited after the reticle was picked); picking one with "Select Reticle..." also
    /// fills the fields, see <see cref="SelectReticle"/>.
    /// </summary>
    public ReticleDefinition? Reticle
    {
        get => _reticle;
        set
        {
            _reticle = value;
            ReticleNameText.Text = value == null ? "(none)" : (string.IsNullOrWhiteSpace(value.Name) ? "(unnamed)" : value.Name);
            ClearReticleButton.IsEnabled = value != null;
            ReticleChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The sight (height + optional clicks), or null when the sight height is not set.</summary>
    public Sight? Sight
    {
        get => BuildSight(SightHeightControl.GetValue<DistanceUnit>());
        set
        {
            if (value == null)
            {
                SightHeightControl.Value = null;
                VerticalClickControl.Value = null;
                HorizontalClickControl.Value = null;
                return;
            }

            SightHeightControl.SetValue(value.SightHeight);

            if (value.VerticalClick.HasValue)
                VerticalClickControl.SetValue(value.VerticalClick.Value);
            else
                VerticalClickControl.Value = null;

            if (value.HorizontalClick.HasValue)
                HorizontalClickControl.SetValue(value.HorizontalClick.Value);
            else
                HorizontalClickControl.Value = null;
        }
    }

    /// <summary>The barrel rifling (twist step + direction), or null when no direction is selected.</summary>
    public Rifling? Rifling
    {
        get
        {
            var dirIndex = RiflingDirectionCombo.SelectedIndex;
            if (dirIndex <= 0 || RiflingStepControl.IsEmpty)
                return null;

            var step = RiflingStepControl.GetValue<DistanceUnit>();
            if (step == null)
                return null;

            var direction = dirIndex == 1 ? TwistDirection.Left : TwistDirection.Right;
            return new Rifling(step.Value, direction);
        }
        set
        {
            if (value == null)
            {
                RiflingDirectionCombo.SelectedIndex = 0;
                RiflingStepControl.Value = null;
                return;
            }

            RiflingDirectionCombo.SelectedIndex = value.Direction == TwistDirection.Left ? 1 : 2;
            RiflingStepControl.SetValue(value.RiflingStep);
        }
    }

    /// <summary>
    /// Quick access to the vertical click size, used to convert elevation clicks to an angle.
    /// </summary>
    public Measurement<AngularUnit>? VerticalClick
        => VerticalClickControl.IsEmpty ? null : VerticalClickControl.GetValue<AngularUnit>();

    /// <summary>
    /// Quick access to the horizontal click size, used to convert windage clicks to an angle.
    /// </summary>
    public Measurement<AngularUnit>? HorizontalClick
        => HorizontalClickControl.IsEmpty ? null : HorizontalClickControl.GetValue<AngularUnit>();

    #endregion

    #region Events

    public event EventHandler? Changed;

    /// <summary>
    /// Raised when the user picks a reticle (not when one is restored), after the sight fields are filled,
    /// so the host can offer the reticle's zeroing data.
    /// </summary>
    public event EventHandler<ReticleDefinition>? ReticleSelected;

    /// <summary>Raised whenever <see cref="Reticle"/> is set, picked, restored or cleared alike.</summary>
    public event EventHandler? ReticleChanged;

    #endregion

    #region Initialization

    private void InitializeControls()
    {
        SightHeightControl.UnitType = typeof(DistanceUnit);
        SightHeightControl.Minimum = 0;
        SightHeightControl.Increment = 1;

        HorizontalClickControl.UnitType = typeof(AngularUnit);
        HorizontalClickControl.Minimum = 0;
        HorizontalClickControl.Increment = 0.01;
        HorizontalClickControl.ChangeUnit(AngularUnit.Mil, 2, false);

        VerticalClickControl.UnitType = typeof(AngularUnit);
        VerticalClickControl.Minimum = 0;
        VerticalClickControl.Increment = 0.01;
        VerticalClickControl.ChangeUnit(AngularUnit.Mil, 2, false);

        RiflingStepControl.UnitType = typeof(DistanceUnit);
        RiflingStepControl.Minimum = 0;
        RiflingStepControl.Increment = 1;

        // Populate rifling direction combo
        RiflingDirectionCombo.Items.Add("Not Set");
        RiflingDirectionCombo.Items.Add("Left");
        RiflingDirectionCombo.Items.Add("Right");
        RiflingDirectionCombo.SelectedIndex = 0;
    }

    private void LoadDictionary() => SetDictionary(BallisticDictionary.LoadForUse());

    /// <summary>Replaces the preset dictionary and repopulates the preset combos.</summary>
    internal void SetDictionary(BallisticDictionary dictionary)
    {
        _dictionary = dictionary;

        _applyingPreset = true;
        BarrelPresetCombo.Items.Clear();
        BarrelPresetCombo.Items.Add("(select)");
        foreach (var barrel in _dictionary.Barrels)
            BarrelPresetCombo.Items.Add(barrel.Name);
        BarrelPresetCombo.SelectedIndex = 0;
        _applyingPreset = false;
    }

    private void WireEvents()
    {
        SightHeightControl.Changed += OnFieldChanged;
        HorizontalClickControl.Changed += OnFieldChanged;
        VerticalClickControl.Changed += OnFieldChanged;
        RiflingStepControl.Changed += OnFieldChanged;

        RiflingDirectionCombo.SelectionChanged += OnRiflingDirectionChanged;
        BarrelPresetCombo.SelectionChanged += OnBarrelPresetChanged;

        SelectReticleButton.Click += OnSelectReticle;
        ClearReticleButton.Click += OnClearReticle;
    }

    /// <summary>
    /// When a field changes, drop the corresponding preset back to "(select)" only if the fields no
    /// longer match the applied preset. This keeps the preset selected after it is applied (the apply
    /// itself sets values that still match) while reverting on a genuine user edit.
    /// </summary>
    private void OnFieldChanged(object? sender, EventArgs e)
    {
        if (!_applyingPreset && sender == RiflingStepControl)
        {
            if (_barrelPreset != null && !BarrelMatches(_barrelPreset))
                ClearPreset(BarrelPresetCombo, ref _barrelPreset);
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ClearPreset<T>(ComboBox combo, ref T? preset) where T : class
    {
        preset = null;
        if (combo.SelectedIndex != 0)
        {
            _applyingPreset = true;
            combo.SelectedIndex = 0;
            _applyingPreset = false;
        }
    }

    private bool BarrelMatches(BarrelDictionaryEntry preset)
    {
        var rifling = Rifling;
        return rifling != null &&
               rifling.Direction == preset.Direction &&
               CloseDistance(rifling.RiflingStep, preset.Step);
    }

    private static bool CloseDistance(Measurement<DistanceUnit>? a, Measurement<DistanceUnit>? b)
    {
        if (a == null && b == null) return true;
        if (a == null || b == null) return false;
        return Math.Abs(a.Value.In(DistanceUnit.Millimeter) - b.Value.In(DistanceUnit.Millimeter)) < 0.05;
    }

    #endregion

    #region Unit Switching

    private void ApplyMeasurementSystem()
    {
        var convert = ConvertOnSystemChange;
        if (_measurementSystem == MeasurementSystem.Metric)
        {
            SightHeightControl.ChangeUnit(DistanceUnit.Millimeter, 0, convert);
            RiflingStepControl.ChangeUnit(DistanceUnit.Millimeter, 0, convert);
        }
        else
        {
            SightHeightControl.ChangeUnit(DistanceUnit.Inch, 1, convert);
            RiflingStepControl.ChangeUnit(DistanceUnit.Inch, 1, convert);
        }
        // Click units (Angular) are NOT affected by measurement system switch
    }

    #endregion

    #region Public Methods

    public void Clear()
    {
        _barrelPreset = null;

        _applyingPreset = true;
        BarrelPresetCombo.SelectedIndex = 0;
        _applyingPreset = false;

        Reticle = null;

        SightHeightControl.Value = null;
        HorizontalClickControl.Value = null;
        VerticalClickControl.Value = null;
        RiflingDirectionCombo.SelectedIndex = 0;
        RiflingStepControl.Value = null;
    }

    /// <summary>
    /// Makes <paramref name="reticle"/> the scope's reticle the way picking it does: fills the sight height and
    /// click values the reticle carries (a value it lacks leaves the field as it is; the rifling is never
    /// touched, a reticle's rifling is an assumed barrel) and raises <see cref="ReticleSelected"/>.
    /// </summary>
    public void SelectReticle(ReticleDefinition reticle)
    {
        Reticle = reticle;

        if (reticle.SightHeight.HasValue)
            SightHeightControl.SetValue(reticle.SightHeight.Value);
        if (reticle.VerticalClick.HasValue)
            VerticalClickControl.SetValue(reticle.VerticalClick.Value);
        if (reticle.HorizontalClick.HasValue)
            HorizontalClickControl.SetValue(reticle.HorizontalClick.Value);

        ReticleSelected?.Invoke(this, reticle);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// The sight with an empty sight height replaced by <paramref name="sightHeight"/>; the click values are kept
    /// as entered.
    /// </summary>
    public Sight SightWithDefaultHeight(Measurement<DistanceUnit> sightHeight)
        => BuildSight(SightHeightControl.GetValue<DistanceUnit>() ?? sightHeight)!;

    private Sight? BuildSight(Measurement<DistanceUnit>? sightHeight)
    {
        if (sightHeight == null)
            return null;

        var vClick = VerticalClickControl.IsEmpty ? null : VerticalClickControl.GetValue<AngularUnit>();
        var hClick = HorizontalClickControl.IsEmpty ? null : HorizontalClickControl.GetValue<AngularUnit>();

        return new Sight()
        {
            SightHeight = sightHeight.Value,
            VerticalClick = vClick,
            HorizontalClick = hClick,
        };
    }

    #endregion

    #region Event Handlers

    private async void OnSelectReticle(object? sender, RoutedEventArgs e)
    {
        if (FileDialogService == null)
            return;

        var path = await FileDialogService.OpenFileAsync(new FileDialogOptions
        {
            Title = "Select Reticle",
            DefaultExtension = ".reticle",
            InitialDirectory = DataFolders.Reticles,
            Filters = { new Services.FileDialogFilter("Reticles", "reticle") },
        });
        if (path == null)
            return;

        ReticleDefinition reticle;
        try
        {
            using var fs = File.OpenRead(path);
            reticle = fs.BallisticXmlDeserialize<ReticleDefinition>();
        }
        catch (Exception ex)
        {
            // Shown where the name goes; the reticle in use, if any, stays and is named.
            ReticleNameText.Text = $"Error: {ex.Message}" +
                                   (_reticle == null ? "" : $" (still using {_reticle.Name})");
            return;
        }

        SelectReticle(reticle);
    }

    private void OnClearReticle(object? sender, RoutedEventArgs e)
    {
        Reticle = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnRiflingDirectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        RiflingStepControl.IsEnabled = RiflingDirectionCombo.SelectedIndex > 0;
        if (!_applyingPreset)
        {
            if (_barrelPreset != null && !BarrelMatches(_barrelPreset))
                ClearPreset(BarrelPresetCombo, ref _barrelPreset);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnBarrelPresetChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_applyingPreset)
            return;

        var index = BarrelPresetCombo.SelectedIndex - 1; // 0 == "(select)"
        if (index < 0 || index >= _dictionary.Barrels.Count)
        {
            _barrelPreset = null;
            return;
        }

        var preset = _dictionary.Barrels[index];

        _applyingPreset = true;
        RiflingDirectionCombo.SelectedIndex = preset.Direction == TwistDirection.Left ? 1 : 2;
        RiflingStepControl.IsEnabled = true;
        RiflingStepControl.SetValue(preset.Step);
        _applyingPreset = false;

        _barrelPreset = preset;

        Changed?.Invoke(this, EventArgs.Empty);
    }

    #endregion
}
