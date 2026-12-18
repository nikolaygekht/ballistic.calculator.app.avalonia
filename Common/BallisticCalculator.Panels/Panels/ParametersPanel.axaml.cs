using Avalonia.Controls;
using Avalonia.Interactivity;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Types;
using Gehtsoft.Measurements;
using System;
using System.Collections.Generic;

namespace BallisticCalculator.Panels.Panels;

public partial class ParametersPanel : UserControl
{
    private MeasurementSystem _measurementSystem = MeasurementSystem.Metric;
    private RiflePanel? _riflePanel;

    // The marks listed in TurretMarkCombo after "(none)", and the scale they belong to.
    private readonly List<TurretMark> _turretMarks = new();
    private TurretScale? _turretScale;

    public ParametersPanel()
    {
        InitializeComponent();
        InitializeControls();
        WireEvents();
        ApplyMeasurementSystem();
    }

    #region Properties

    public bool ConvertOnSystemChange { get; set; } = true;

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

    /// <summary>
    /// Reference to the RiflePanel, used to convert V/H clicks to an angle via the sight's click sizes, and
    /// to offer the marks of its reticle's custom vertical turret scale.
    /// </summary>
    public RiflePanel? RiflePanel
    {
        get => _riflePanel;
        set
        {
            if (_riflePanel != null)
            {
                _riflePanel.Changed -= OnRiflePanelChanged;
                _riflePanel.ReticleChanged -= OnRiflePanelChanged;
            }
            _riflePanel = value;
            if (_riflePanel != null)
            {
                _riflePanel.Changed += OnRiflePanelChanged;
                _riflePanel.ReticleChanged += OnRiflePanelChanged;
            }
            RefreshTurretMarks();
        }
    }

    public bool IsEmpty => MaxRangeControl.IsEmpty && StepControl.IsEmpty;

    /// <summary>
    /// The shot parameters, or null while the maximum range or the step is missing. To default those two and
    /// keep the rest of the tab, use <see cref="ParametersWithDefaultRange"/>.
    /// </summary>
    public ShotParameters? Parameters
    {
        get => BuildParameters(MaxRangeControl.GetValue<DistanceUnit>(), StepControl.GetValue<DistanceUnit>());
        set
        {
            if (value == null)
            {
                Clear();
                return;
            }

            MaxRangeControl.SetValue(value.MaximumDistance);
            StepControl.SetValue(value.Step);

            if (value.ShotAngle.HasValue)
                AngleControl.SetValue(value.ShotAngle.Value);
            else
                AngleControl.Value = null;

            VClicksControl.Value = AngleToClicks(value.ShotDropAdjustment, RiflePanel?.VerticalClick);
            HClicksControl.Value = AngleToClicks(value.ShotWindageAdjustment, RiflePanel?.HorizontalClick);

            if (value.BarrelAzimuth.HasValue || value.Latitude.HasValue)
            {
                CoriolisCheckBox.IsChecked = true;

                if (value.BarrelAzimuth.HasValue)
                {
                    AzimuthControl.SetValue(value.BarrelAzimuth.Value);
                    AzimuthIndicator.Direction = value.BarrelAzimuth.Value.In(AngularUnit.Degree);
                }
                else
                {
                    AzimuthControl.Value = null;
                    AzimuthIndicator.Direction = 0;
                }

                if (value.Latitude.HasValue)
                {
                    var latDegrees = value.Latitude.Value.In(AngularUnit.Degree);
                    LatitudeControl.SetValue(new Measurement<AngularUnit>(Math.Abs(latDegrees), AngularUnit.Degree));
                    LatitudeHemisphere.SelectedIndex = latDegrees < 0 ? 1 : 0;
                }
                else
                {
                    LatitudeControl.Value = null;
                    LatitudeHemisphere.SelectedIndex = 0;
                }
            }
            else
            {
                CoriolisCheckBox.IsChecked = false;
                AzimuthControl.Value = null;
                AzimuthIndicator.Direction = 0;
                LatitudeControl.Value = null;
                LatitudeHemisphere.SelectedIndex = 0;
            }
        }
    }

    /// <summary>
    /// The shot parameters with an empty maximum range or step replaced by the given defaults; everything else
    /// on the tab — dialled clicks, shot angle, Coriolis inputs — is kept as entered.
    /// </summary>
    public ShotParameters ParametersWithDefaultRange(Measurement<DistanceUnit> maximumDistance,
                                                     Measurement<DistanceUnit> step)
        => BuildParameters(MaxRangeControl.GetValue<DistanceUnit>() ?? maximumDistance,
                           StepControl.GetValue<DistanceUnit>() ?? step)!;

    private ShotParameters? BuildParameters(Measurement<DistanceUnit>? maxRange, Measurement<DistanceUnit>? step)
    {
        if (maxRange == null || step == null)
            return null;

        var parms = new ShotParameters()
        {
            MaximumDistance = maxRange.Value,
            Step = step.Value,
        };

        if (!AngleControl.IsEmpty)
        {
            var angle = AngleControl.GetValue<AngularUnit>();
            if (angle != null)
                parms.ShotAngle = angle.Value;
        }

        // Dialed clicks -> angular adjustment (needs the sight's click size). These are
        // passed separately from the shot angle and accumulate on top of the zero.
        parms.ShotDropAdjustment = ClicksToAngle((double)(VClicksControl.Value ?? 0), RiflePanel?.VerticalClick);
        parms.ShotWindageAdjustment = ClicksToAngle((double)(HClicksControl.Value ?? 0), RiflePanel?.HorizontalClick);

        // Coriolis / Eötvös inputs, only when enabled.
        if (CoriolisCheckBox.IsChecked == true)
        {
            if (!AzimuthControl.IsEmpty)
            {
                var azimuth = AzimuthControl.GetValue<AngularUnit>();
                if (azimuth != null)
                    parms.BarrelAzimuth = azimuth.Value;
            }

            // Latitude magnitude (0-90) + N/S hemisphere -> signed degrees (North +, South -).
            double latMagnitude = 0;
            if (!LatitudeControl.IsEmpty)
            {
                var latitude = LatitudeControl.GetValue<AngularUnit>();
                if (latitude != null)
                    latMagnitude = latitude.Value.In(AngularUnit.Degree);
            }
            var south = LatitudeHemisphere.SelectedIndex == 1;
            parms.Latitude = new Measurement<AngularUnit>(south ? -latMagnitude : latMagnitude, AngularUnit.Degree);
        }

        return parms;
    }

    #endregion

    #region Events

    public event EventHandler? Changed;

    #endregion

    #region Initialization

    private void InitializeControls()
    {
        MaxRangeControl.UnitType = typeof(DistanceUnit);
        MaxRangeControl.Minimum = 0;
        MaxRangeControl.Increment = 100;

        StepControl.UnitType = typeof(DistanceUnit);
        StepControl.Minimum = 0;
        StepControl.Increment = 10;

        AngleControl.UnitType = typeof(AngularUnit);
        AngleControl.Increment = 1;
        AngleControl.ChangeUnit(AngularUnit.Degree, 1, false);

        AzimuthControl.UnitType = typeof(AngularUnit);
        AzimuthControl.Minimum = 0;
        AzimuthControl.Maximum = 360;
        AzimuthControl.Increment = 1;
        AzimuthControl.ChangeUnit(AngularUnit.Degree, 1, false);

        LatitudeControl.UnitType = typeof(AngularUnit);
        LatitudeControl.Minimum = 0;
        LatitudeControl.Maximum = 90;
        LatitudeControl.Increment = 1;
        LatitudeControl.ChangeUnit(AngularUnit.Degree, 1, false);
        // LatitudeHemisphere (N/S ComboBox) is configured in XAML.
    }

    private void WireEvents()
    {
        MaxRangeControl.Changed += (s, e) => Changed?.Invoke(this, EventArgs.Empty);
        StepControl.Changed += (s, e) => Changed?.Invoke(this, EventArgs.Empty);
        AngleControl.Changed += (s, e) => Changed?.Invoke(this, EventArgs.Empty);
        VClicksControl.ValueChanged += (s, e) =>
        {
            ShowTurretMarkOfClicks();
            Changed?.Invoke(this, EventArgs.Empty);
        };
        TurretMarkCombo.SelectionChanged += OnTurretMarkSelected;
        HClicksControl.ValueChanged += (s, e) => Changed?.Invoke(this, EventArgs.Empty);

        AzimuthControl.Changed += (s, e) =>
        {
            var az = AzimuthControl.IsEmpty ? null : AzimuthControl.GetValue<AngularUnit>();
            if (az != null)
                AzimuthIndicator.Direction = az.Value.In(AngularUnit.Degree);
            Changed?.Invoke(this, EventArgs.Empty);
        };
        AzimuthIndicator.Changed += (s, e) =>
        {
            AzimuthControl.SetValue(new Measurement<AngularUnit>(AzimuthIndicator.Direction, AngularUnit.Degree));
            Changed?.Invoke(this, EventArgs.Empty);
        };

        LatitudeControl.Changed += (s, e) => Changed?.Invoke(this, EventArgs.Empty);
        LatitudeHemisphere.SelectionChanged += (s, e) => Changed?.Invoke(this, EventArgs.Empty);
        CoriolisCheckBox.IsCheckedChanged += OnCoriolisChanged;
    }

    #endregion

    #region Unit Switching

    private void ApplyMeasurementSystem()
    {
        var convert = ConvertOnSystemChange;
        if (_measurementSystem == MeasurementSystem.Metric)
        {
            MaxRangeControl.ChangeUnit(DistanceUnit.Meter, 0, convert);
            StepControl.ChangeUnit(DistanceUnit.Meter, 0, convert);
        }
        else
        {
            MaxRangeControl.ChangeUnit(DistanceUnit.Yard, 0, convert);
            StepControl.ChangeUnit(DistanceUnit.Yard, 0, convert);
        }
        // Angle units (shot angle, azimuth, latitude) are NOT affected by measurement system switch
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Everything wrong with the parameters, as sentences to show the user. A click count is meaningless
    /// without a click size, so <see cref="ClicksToAngle"/> can only discard it — and the click size lives
    /// on the <b>Rifle</b> tab, which is what makes it easy to have one without the other (finding F-5;
    /// several shipped sight presets carry no click values at all).
    /// </summary>
    public List<string> Problems()
    {
        var problems = new List<string>();

        if ((VClicksControl.Value ?? 0) != 0 && RiflePanel?.VerticalClick == null)
            problems.Add("V-Clicks are dialled, but the sight has no vertical click size — " +
                         "fill in Vertical click on the Rifle tab.");

        if ((HClicksControl.Value ?? 0) != 0 && RiflePanel?.HorizontalClick == null)
            problems.Add("H-Clicks are dialled, but the sight has no horizontal click size — " +
                         "fill in Horizontal click on the Rifle tab.");

        return problems;
    }

    public void Clear()
    {
        MaxRangeControl.Value = null;
        StepControl.Value = null;
        AngleControl.Value = null;
        VClicksControl.Value = 0;
        HClicksControl.Value = 0;
        CoriolisCheckBox.IsChecked = false;
        AzimuthControl.Value = null;
        AzimuthIndicator.Direction = 0;
        LatitudeControl.Value = null;
        LatitudeHemisphere.SelectedIndex = 0;
    }

    #endregion

    #region Private Methods

    private void OnRiflePanelChanged(object? sender, EventArgs e) => RefreshTurretMarks();

    /// <summary>
    /// Rebuilds the turret mark list from the reticle's vertical scale. The row is hidden when there is no scale
    /// (or its zero mark names no mark, so no mark means anything); the list is disabled until the sight has a
    /// vertical click size, since a mark is dialled in clicks.
    /// </summary>
    private void RefreshTurretMarks()
    {
        var scale = _riflePanel?.Reticle?.VerticalScale;
        var marks = new List<TurretMark>();
        if (scale != null)
        {
            try
            {
                foreach (var mark in scale.Marks)
                {
                    if (mark == null) continue;
                    scale.MarkAdjustment(mark); // throws when the zero mark is missing
                    marks.Add(mark);
                }
            }
            catch (InvalidOperationException)
            {
                marks.Clear();
            }
        }

        bool same = ReferenceEquals(scale, _turretScale) && marks.Count == _turretMarks.Count;
        for (int i = 0; same && i < marks.Count; i++)
            same = ReferenceEquals(marks[i], _turretMarks[i]);

        if (!same)
        {
            _turretScale = scale;
            _turretMarks.Clear();
            _turretMarks.AddRange(marks);
            TurretMarkCombo.Items.Clear();
            TurretMarkCombo.Items.Add("(none)");
            foreach (var mark in marks)
                TurretMarkCombo.Items.Add(mark.Name);
            TurretMarkRow.IsVisible = marks.Count > 0;
            ToolTip.SetTip(TurretMarkCombo, scale?.Name);
        }

        TurretMarkCombo.IsEnabled = MarkClickSize() != null;
        ShowTurretMarkOfClicks();
    }

    /// <summary>The vertical click size, when it is usable to dial a mark.</summary>
    private Measurement<AngularUnit>? MarkClickSize()
    {
        var click = _riflePanel?.VerticalClick;
        return click == null || click.Value.Value == 0 ? null : click;
    }

    /// <summary>The whole clicks that dial <paramref name="mark"/>, rounded away from zero at a half.</summary>
    private decimal ClicksOfMark(TurretMark mark, Measurement<AngularUnit> click)
    {
        var adjustment = _turretScale!.MarkAdjustment(mark);
        return (decimal)Math.Round(adjustment.In(click.Unit) / click.Value, MidpointRounding.AwayFromZero);
    }

    /// <summary>Selects the mark whose clicks are dialled, or "(none)" when no mark matches.</summary>
    private void ShowTurretMarkOfClicks()
    {
        if (_turretMarks.Count == 0)
            return;

        int index = 0;
        var click = MarkClickSize();
        var clicks = VClicksControl.Value ?? 0;

        // Two marks can round to the same clicks: the one picked stays picked.
        int current = TurretMarkCombo.SelectedIndex;
        if (click != null && current >= 1 && current <= _turretMarks.Count &&
            ClicksOfMark(_turretMarks[current - 1], click.Value) == clicks)
            return;

        if (click != null)
        {
            for (int i = 0; i < _turretMarks.Count; i++)
            {
                if (ClicksOfMark(_turretMarks[i], click.Value) == clicks)
                {
                    index = i + 1;
                    break;
                }
            }
        }
        TurretMarkCombo.SelectedIndex = index;
    }

    private void OnTurretMarkSelected(object? sender, SelectionChangedEventArgs e)
    {
        int index = TurretMarkCombo.SelectedIndex;
        var click = MarkClickSize();
        if (index < 1 || index > _turretMarks.Count || click == null)
            return; // "(none)" only shows that the clicks are not on a mark

        VClicksControl.Value = ClicksOfMark(_turretMarks[index - 1], click.Value);
    }

    /// <summary>Convert a click count to an angular adjustment using the sight's click size.</summary>
    private static Measurement<AngularUnit>? ClicksToAngle(double clicks, Measurement<AngularUnit>? clickSize)
    {
        if (clicks == 0 || clickSize == null)
            return null;
        return new Measurement<AngularUnit>(clickSize.Value.Value * clicks, clickSize.Value.Unit);
    }

    /// <summary>Convert an angular adjustment back to a (rounded) click count using the sight's click size.</summary>
    private static decimal AngleToClicks(Measurement<AngularUnit>? adjustment, Measurement<AngularUnit>? clickSize)
    {
        if (adjustment == null || clickSize == null || clickSize.Value.Value == 0)
            return 0;
        var clicks = Math.Round(adjustment.Value.In(clickSize.Value.Unit) / clickSize.Value.Value);
        return (decimal)clicks;
    }

    #endregion

    #region Event Handlers

    private void OnCoriolisChanged(object? sender, RoutedEventArgs e)
    {
        var enabled = CoriolisCheckBox.IsChecked == true;
        AzimuthControl.IsEnabled = enabled;
        AzimuthIndicator.IsEnabled = enabled;
        LatitudeControl.IsEnabled = enabled;
        LatitudeHemisphere.IsEnabled = enabled;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    #endregion
}
