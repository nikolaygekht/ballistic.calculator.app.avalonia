using Avalonia.Controls;
using Avalonia.Interactivity;
using BallisticCalculator;
using BallisticCalculator.Controls.Controls;
using BallisticCalculator.Panels.Services;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Serialization;
using BallisticCalculator.Types;
using Gehtsoft.Measurements;
using ReticleEditor.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ReticleEditor.Views.Dialogs;

/// <summary>
/// Edits the zeroing data of a reticle (BallisticCalculator 1.1.14): sight height, zero distance, vertical
/// offset of the zero impact, rifling and ammunition — the setup the reticle, typically its BDC, is made for.
/// <para>
/// Every value is optional: an empty field (no rifling direction, ammunition not ticked) is written as
/// <c>null</c>, which keeps it out of the file. The reticle is changed only by <see cref="Save"/>.
/// </para>
/// </summary>
public partial class EditZeroingDataDialog : Window
{
    private readonly ReticleDefinition _reticle;
    private readonly IFileDialogService? _fileDialogService;

    public EditZeroingDataDialog(ReticleDefinition reticle, IFileDialogService? fileDialogService = null)
    {
        _reticle = reticle ?? throw new ArgumentNullException(nameof(reticle));
        _fileDialogService = fileDialogService;
        InitializeComponent();

        InitializeControls();
        PopulateFromReticle();
        WireEvents();

        WindowStateManager.RestoreDialogSize(this, nameof(EditZeroingDataDialog));
        Closing += (s, e) => WindowStateManager.SaveDialogSize(this, nameof(EditZeroingDataDialog));
    }

    private void InitializeControls()
    {
        // Units for an empty field; a loaded value keeps its own unit.
        SetUpDistance(SightHeightControl, DistanceUnit.Millimeter, 0, 1, minimum: 0);
        SetUpDistance(ZeroDistanceControl, DistanceUnit.Meter, 0, 10, minimum: 0);
        SetUpDistance(VerticalOffsetControl, DistanceUnit.Centimeter, 1, 1, minimum: null);
        SetUpDistance(RiflingStepControl, DistanceUnit.Millimeter, 0, 1, minimum: 0);

        RiflingDirectionCombo.Items.Add("Not Set");
        RiflingDirectionCombo.Items.Add("Left");
        RiflingDirectionCombo.Items.Add("Right");
        RiflingDirectionCombo.SelectedIndex = 0;

        AmmoSubPanel.FileDialogService = _fileDialogService;
    }

    private static void SetUpDistance(MeasurementControl control, DistanceUnit unit, int decimals,
                                      double increment, double? minimum)
    {
        control.UnitType = typeof(DistanceUnit);
        control.Increment = increment;
        if (minimum.HasValue)
            control.Minimum = minimum.Value;
        control.ChangeUnit(unit, decimals, false);
        control.Value = null;
    }

    private void PopulateFromReticle()
    {
        SetOrClear(SightHeightControl, _reticle.SightHeight);
        SetOrClear(ZeroDistanceControl, _reticle.ZeroDistance);
        SetOrClear(VerticalOffsetControl, _reticle.VerticalOffset);

        if (_reticle.Rifling != null)
        {
            RiflingDirectionCombo.SelectedIndex = _reticle.Rifling.Direction == TwistDirection.Left ? 1 : 2;
            RiflingStepControl.SetValue(_reticle.Rifling.RiflingStep);
        }
        else
        {
            RiflingDirectionCombo.SelectedIndex = 0;
            RiflingStepControl.Value = null;
        }

        if (_reticle.Ammunition != null)
        {
            AmmunitionCheckBox.IsChecked = true;
            AmmoSubPanel.Ammunition = _reticle.Ammunition;
        }
        else
        {
            AmmunitionCheckBox.IsChecked = false;
            AmmoSubPanel.Clear();
        }

        UpdateEnabledState();
    }

    private static void SetOrClear(MeasurementControl control, Measurement<DistanceUnit>? value)
    {
        if (value.HasValue)
            control.SetValue(value.Value);
        else
            control.Value = null;
    }

    private void WireEvents()
    {
        RiflingDirectionCombo.SelectionChanged += (s, e) => UpdateEnabledState();
        AmmunitionCheckBox.IsCheckedChanged += (s, e) => UpdateEnabledState();
    }

    private void UpdateEnabledState()
    {
        RiflingStepControl.IsEnabled = RiflingDirectionCombo.SelectedIndex > 0;

        var ammunition = AmmunitionCheckBox.IsChecked == true;
        AmmoSubPanel.IsEnabled = ammunition;
        LoadAmmunitionButton.IsEnabled = ammunition && _fileDialogService != null;
    }

    /// <summary>
    /// Why the data cannot be saved as entered; empty when it can. A ticked ammunition or a chosen rifling
    /// direction that is not complete would otherwise read as <c>null</c> and silently drop what the user
    /// meant to record.
    /// </summary>
    public List<string> Problems()
    {
        var problems = new List<string>();

        var zeroDistance = Read(ZeroDistanceControl);
        if (zeroDistance != null && zeroDistance.Value.Value <= 0)
            problems.Add("Zero distance must be greater than zero.");

        if (RiflingDirectionCombo.SelectedIndex > 0)
        {
            var step = Read(RiflingStepControl);
            if (step == null)
                problems.Add("Twist rate is not specified.");
            else if (step.Value.Value <= 0)
                problems.Add("Twist rate must be greater than zero.");
        }

        if (AmmunitionCheckBox.IsChecked == true && AmmoSubPanel.Ammunition == null)
            problems.AddRange(AmmoSubPanel.Problems().Select(p => $"Ammunition: {p}"));

        return problems;
    }

    /// <summary>Writes the controls into the reticle; an empty field becomes <c>null</c>.</summary>
    public void Save()
    {
        _reticle.SightHeight = Read(SightHeightControl);
        _reticle.ZeroDistance = Read(ZeroDistanceControl);
        _reticle.VerticalOffset = Read(VerticalOffsetControl);

        var step = Read(RiflingStepControl);
        _reticle.Rifling = RiflingDirectionCombo.SelectedIndex > 0 && step != null
            ? new Rifling(step.Value, RiflingDirectionCombo.SelectedIndex == 1 ? TwistDirection.Left : TwistDirection.Right)
            : null;

        _reticle.Ammunition = AmmunitionCheckBox.IsChecked == true ? AmmoSubPanel.Ammunition : null;
    }

    private static Measurement<DistanceUnit>? Read(MeasurementControl control) =>
        control.IsEmpty ? null : control.GetValue<DistanceUnit>();

    private async void OnLoadAmmunition(object? sender, RoutedEventArgs e)
    {
        if (_fileDialogService == null)
            return;

        var fileName = await _fileDialogService.OpenFileAsync(new FileDialogOptions
        {
            Title = "Load Ammunition",
            DefaultExtension = "ammox",
            InitialDirectory = DataFolders.Ammo,
            Filters = { new BallisticCalculator.Panels.Services.FileDialogFilter("Ammunition Files", "ammox", "ammo") },
        });
        if (fileName == null)
            return;

        try
        {
            var entry = fileName.EndsWith(".ammo", StringComparison.OrdinalIgnoreCase)
                ? BallisticXmlDeserializer.ReadLegacyAmmunitionLibraryEntryFromFile(fileName)
                : BallisticXmlDeserializer.ReadFromFile<AmmunitionLibraryEntry>(fileName);

            if (entry?.Ammunition != null)
                AmmoSubPanel.Ammunition = entry.Ammunition;
            ShowProblems(new List<string>());
        }
        catch (Exception ex)
        {
            ShowProblems(new List<string> { $"Cannot load {System.IO.Path.GetFileName(fileName)}: {ex.Message}" });
        }
    }

    private void ShowProblems(List<string> problems)
    {
        ProblemsText.Text = string.Join(Environment.NewLine, problems);
        ProblemsText.IsVisible = problems.Count > 0;
    }

    /// <summary>
    /// What OK does: shows the <see cref="Problems"/> and leaves the reticle untouched when there are any,
    /// otherwise saves. True when saved.
    /// </summary>
    internal bool TryAccept()
    {
        var problems = Problems();
        ShowProblems(problems);
        if (problems.Count > 0)
            return false;

        var before = Snapshot(_reticle);
        Save();
        Changed = Snapshot(_reticle) != before;
        return true;
    }

    /// <summary>
    /// Whether the accepted values differ from what the reticle had. OK on a dialog the user only looked at
    /// rewrites the same values (the ammunition as a new object), which must not mark the document modified.
    /// </summary>
    public bool Changed { get; private set; }

    /// <summary>
    /// The zeroing data as one comparable string: values in fixed units to six significant digits, so a value
    /// read back from a control in its own unit compares equal to the stored one.
    /// </summary>
    private static string Snapshot(ReticleDefinition reticle)
    {
        static string D(Measurement<DistanceUnit>? v) => v?.In(DistanceUnit.Meter).ToString("G6", CultureInfo.InvariantCulture) ?? "-";
        var ammo = reticle.Ammunition;
        return string.Join("|",
            D(reticle.SightHeight), D(reticle.ZeroDistance), D(reticle.VerticalOffset),
            reticle.Rifling == null ? "-" : $"{D(reticle.Rifling.RiflingStep)}{reticle.Rifling.Direction}",
            ammo == null ? "-" : string.Join(";",
                ammo.Weight.In(WeightUnit.Grain).ToString("G6", CultureInfo.InvariantCulture),
                ammo.BallisticCoefficient.ToString(),
                ammo.MuzzleVelocity.In(VelocityUnit.MetersPerSecond).ToString("G6", CultureInfo.InvariantCulture),
                D(ammo.BulletDiameter), D(ammo.BulletLength)));
    }

    private void OnOK(object? sender, RoutedEventArgs e)
    {
        if (TryAccept())
            Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}
