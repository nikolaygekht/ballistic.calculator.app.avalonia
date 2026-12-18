using Avalonia.Controls;
using Avalonia.Interactivity;
using BallisticCalculator;
using BallisticCalculator.Controls.Controls;
using BallisticCalculator.Reticle.Data;
using Gehtsoft.Measurements;
using ReticleEditor.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ReticleEditor.Views.Dialogs;

/// <summary>
/// Edits the scope's turrets the reticle carries (BallisticCalculator 1.1.14.1): the click values of the standard
/// vertical and horizontal turrets and the custom vertical scale. The marks are edited on a copy; the reticle
/// changes only in <see cref="Save"/> on OK. The horizontal scale is not edited here and is kept as it is.
/// </summary>
public partial class EditTurretsDialog : Window
{
    private const string NoZeroMark = "(none)";

    private readonly ReticleDefinition _reticle;
    private readonly AngularUnit _defaultUnit;
    private readonly List<TurretMark> _marks;

    public EditTurretsDialog(ReticleDefinition reticle)
    {
        _reticle = reticle ?? throw new ArgumentNullException(nameof(reticle));
        _defaultUnit = reticle.Size?.X.Unit ?? AngularUnit.Mil;
        _marks = reticle.VerticalScale?.Marks.Select(m => m.Clone()).ToList() ?? new List<TurretMark>();

        InitializeComponent();

        SetUpClick(VerticalClickControl);
        SetUpClick(HorizontalClickControl);
        PopulateFromReticle();

        MarksList.SelectionChanged += (_, _) => UpdateButtonStates();
        MarksList.DoubleTapped += (_, _) => EditSelectedMark();

        WindowStateManager.RestoreDialogSize(this, nameof(EditTurretsDialog));
        Closing += (s, e) => WindowStateManager.SaveDialogSize(this, nameof(EditTurretsDialog));
    }

    private void SetUpClick(MeasurementControl control)
    {
        control.UnitType = typeof(AngularUnit);
        control.Increment = 0.05;
        control.Minimum = 0;
        control.ChangeUnit(_defaultUnit, 3, false);
        control.Value = null;
    }

    private void PopulateFromReticle()
    {
        if (_reticle.VerticalClick != null)
            VerticalClickControl.SetValue(_reticle.VerticalClick.Value);
        if (_reticle.HorizontalClick != null)
            HorizontalClickControl.SetValue(_reticle.HorizontalClick.Value);

        ScaleNameBox.Text = _reticle.VerticalScale?.Name ?? "";
        RefreshMarks(-1, _reticle.VerticalScale?.ZeroMark);
    }

    /// <summary>The marks as edited so far, in order.</summary>
    internal IReadOnlyList<TurretMark> Marks => _marks;

    /// <summary>Whether OK changed anything: OK on a dialog the user only looked at keeps the document clean.</summary>
    public bool Changed { get; private set; }

    /// <summary>A list line: the label and the angle to four decimals, e.g. "3:  1.4 ths".</summary>
    internal static string Format(TurretMark mark)
    {
        var unit = Measurement<AngularUnit>.GetUnitNames().FirstOrDefault(n => n.Item1.Equals(mark.Angle.Unit))?.Item2
                   ?? mark.Angle.Unit.ToString();
        return $"{mark.Name}:  {mark.Angle.Value.ToString("0.####", CultureInfo.InvariantCulture)} {unit}";
    }

    private string? SelectedZeroMark =>
        ZeroMarkCombo.SelectedItem is string name && ZeroMarkCombo.SelectedIndex > 0 ? name : null;

    /// <summary>Rebuilds the list and the zero mark choice, selecting <paramref name="selectIndex"/> and <paramref name="zeroMark"/>.</summary>
    private void RefreshMarks(int selectIndex, string? zeroMark)
    {
        MarksList.ItemsSource = _marks.Select(Format).ToList();
        MarksList.SelectedIndex = selectIndex;

        ZeroMarkCombo.Items.Clear();
        ZeroMarkCombo.Items.Add(NoZeroMark);
        foreach (var mark in _marks)
            ZeroMarkCombo.Items.Add(mark.Name);
        var zeroIndex = zeroMark == null ? -1 : _marks.FindIndex(m => m.Name == zeroMark);
        ZeroMarkCombo.SelectedIndex = zeroIndex + 1;

        UpdateButtonStates();
    }

    private void UpdateButtonStates()
    {
        var index = MarksList.SelectedIndex;
        var selected = index >= 0 && index < _marks.Count;
        EditButton.IsEnabled = selected;
        DeleteButton.IsEnabled = selected;
        UpButton.IsEnabled = selected && index > 0;
        DownButton.IsEnabled = selected && index < _marks.Count - 1;
    }

    /// <summary>Appends a mark and selects it.</summary>
    internal void AddMark(TurretMark mark)
    {
        _marks.Add(mark);
        RefreshMarks(_marks.Count - 1, SelectedZeroMark);
    }

    /// <summary>Replaces the selected mark; renaming the zero mark keeps it the zero mark.</summary>
    internal void ReplaceSelectedMark(TurretMark mark)
    {
        var index = MarksList.SelectedIndex;
        if (index < 0 || index >= _marks.Count)
            return;

        var zero = SelectedZeroMark;
        if (zero != null && zero == _marks[index].Name)
            zero = mark.Name;
        _marks[index] = mark;
        RefreshMarks(index, zero);
    }

    /// <summary>Removes the selected mark and selects the one that took its place.</summary>
    internal void DeleteSelectedMark()
    {
        var index = MarksList.SelectedIndex;
        if (index < 0 || index >= _marks.Count)
            return;

        _marks.RemoveAt(index);
        RefreshMarks(Math.Min(index, _marks.Count - 1), SelectedZeroMark);
    }

    /// <summary>Moves the selected mark up (-1) or down (+1).</summary>
    internal void MoveSelectedMark(int delta)
    {
        var index = MarksList.SelectedIndex;
        var target = index + delta;
        if (index < 0 || index >= _marks.Count || target < 0 || target >= _marks.Count)
            return;

        var mark = _marks[index];
        _marks.RemoveAt(index);
        _marks.Insert(target, mark);
        RefreshMarks(target, SelectedZeroMark);
    }

    private static Measurement<AngularUnit>? Read(MeasurementControl control) =>
        control.IsEmpty ? null : control.GetValue<AngularUnit>();

    internal List<string> Problems()
    {
        var problems = new List<string>();
        var vertical = Read(VerticalClickControl);
        if (vertical != null && vertical.Value.Value <= 0)
            problems.Add("Vertical click must be greater than zero");
        var horizontal = Read(HorizontalClickControl);
        if (horizontal != null && horizontal.Value.Value <= 0)
            problems.Add("Horizontal click must be greater than zero");

        foreach (var name in _marks.GroupBy(m => m.Name).Where(g => g.Count() > 1).Select(g => g.Key))
            problems.Add($"Mark \"{name}\" is used more than once");
        return problems;
    }

    /// <summary>Writes the dialog into the reticle. Empty values become null; a scale without marks is removed.</summary>
    public void Save()
    {
        _reticle.VerticalClick = Read(VerticalClickControl);
        _reticle.HorizontalClick = Read(HorizontalClickControl);
        _reticle.VerticalScale = _marks.Count == 0
            ? null
            : new TurretScale(string.IsNullOrWhiteSpace(ScaleNameBox.Text) ? null : ScaleNameBox.Text.Trim(),
                              SelectedZeroMark,
                              _marks.Select(m => m.Clone()));
    }

    /// <summary>What OK does: shows the problems and leaves the reticle untouched, or saves. True when saved.</summary>
    internal bool TryAccept()
    {
        var problems = Problems();
        ProblemsText.Text = string.Join(Environment.NewLine, problems);
        ProblemsText.IsVisible = problems.Count > 0;
        if (problems.Count > 0)
            return false;

        var before = Snapshot(_reticle);
        Save();
        Changed = Snapshot(_reticle) != before;
        return true;
    }

    /// <summary>
    /// The turret data as one comparable string: angles in milliradians to six significant digits, so a value read
    /// back from a control in its own unit compares equal to the stored one.
    /// </summary>
    private static string Snapshot(ReticleDefinition reticle)
    {
        static string A(Measurement<AngularUnit>? v) => v?.In(AngularUnit.MRad).ToString("G6", CultureInfo.InvariantCulture) ?? "-";
        var scale = reticle.VerticalScale;
        return string.Join("|",
            A(reticle.VerticalClick), A(reticle.HorizontalClick),
            scale == null ? "-" : $"{scale.Name}|{scale.ZeroMark}|" +
                                  string.Join(";", scale.Marks.Select(m => $"{m.Name}={A(m.Angle)}")));
    }

    private AngularUnit NewMarkUnit => _marks.Count > 0 ? _marks[^1].Angle.Unit : _defaultUnit;

    private async void AddNewMark()
    {
        var dialog = new EditTurretMarkDialog(null, NewMarkUnit);
        if (await dialog.ShowDialog<bool?>(this) == true && dialog.Result != null)
            AddMark(dialog.Result);
    }

    private async void EditSelectedMark()
    {
        var index = MarksList.SelectedIndex;
        if (index < 0 || index >= _marks.Count)
            return;

        var dialog = new EditTurretMarkDialog(_marks[index], NewMarkUnit);
        if (await dialog.ShowDialog<bool?>(this) == true && dialog.Result != null)
            ReplaceSelectedMark(dialog.Result);
    }

    private void OnAdd(object? sender, RoutedEventArgs e) => AddNewMark();
    private void OnEdit(object? sender, RoutedEventArgs e) => EditSelectedMark();
    private void OnDelete(object? sender, RoutedEventArgs e) => DeleteSelectedMark();
    private void OnMoveUp(object? sender, RoutedEventArgs e) => MoveSelectedMark(-1);
    private void OnMoveDown(object? sender, RoutedEventArgs e) => MoveSelectedMark(1);

    private void OnOK(object? sender, RoutedEventArgs e)
    {
        if (TryAccept())
            Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
