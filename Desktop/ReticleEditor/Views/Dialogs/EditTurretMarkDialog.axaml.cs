using Avalonia.Controls;
using Avalonia.Interactivity;
using BallisticCalculator;
using Gehtsoft.Measurements;
using ReticleEditor.Utilities;
using System;
using System.Collections.Generic;

namespace ReticleEditor.Views.Dialogs;

/// <summary>
/// Edits one mark of the custom vertical turret scale. It does not change the mark it is given: on OK it
/// builds a new one, <see cref="Result"/>, for the turrets dialog to put in its list.
/// </summary>
public partial class EditTurretMarkDialog : Window
{
    /// <param name="mark">The mark to edit, or null for a new one.</param>
    /// <param name="defaultUnit">The unit of the angle of a new mark.</param>
    public EditTurretMarkDialog(TurretMark? mark, AngularUnit defaultUnit)
    {
        InitializeComponent();

        AngleControl.UnitType = typeof(AngularUnit);
        AngleControl.Increment = 0.1;
        AngleControl.Minimum = -10000;
        AngleControl.ChangeUnit(defaultUnit, 2, false);
        AngleControl.Value = null;

        if (mark != null)
        {
            MarkNameBox.Text = mark.Name;
            AngleControl.SetValue(mark.Angle);
        }

        WindowStateManager.RestoreDialogSize(this, nameof(EditTurretMarkDialog));
        Closing += (s, e) => WindowStateManager.SaveDialogSize(this, nameof(EditTurretMarkDialog));
    }

    /// <summary>The mark built on OK; null until then.</summary>
    public TurretMark? Result { get; private set; }

    internal List<string> Problems()
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(MarkNameBox.Text))
            problems.Add("The label is not set");
        if (AngleControl.IsEmpty || AngleControl.GetValue<AngularUnit>() == null)
            problems.Add("The angle is not set");
        return problems;
    }

    /// <summary>What OK does: shows the problems, or builds <see cref="Result"/>. True when built.</summary>
    internal bool TryAccept()
    {
        var problems = Problems();
        ProblemsText.Text = string.Join(Environment.NewLine, problems);
        ProblemsText.IsVisible = problems.Count > 0;
        if (problems.Count > 0)
            return false;

        Result = new TurretMark(MarkNameBox.Text!.Trim(), AngleControl.GetValue<AngularUnit>()!.Value);
        return true;
    }

    private void OnOK(object? sender, RoutedEventArgs e)
    {
        if (TryAccept())
            Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
