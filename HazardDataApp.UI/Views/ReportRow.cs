using HazardDataApp.BusinessLogic.Models;
using System.ComponentModel;

namespace HazardDataApp.UI.Views;

// Display-only formatting stays outside the business and database layers.
public sealed class ReportRow(Report report, int index) : INotifyPropertyChanged
{
    private bool isSelected;

    public Report Report { get; } = report;
    public Color Background => IsSelected
        ? Color.FromArgb("#DDF0F3")
        : Color.FromArgb(index % 2 == 0 ? "#F3F7FB" : "#FFFFFF");
    public string PublicLabel => Report.Published ? "Yes" : "No";
    public string StatusLabel => Report.IsResolved ? "Resolved" : "Unresolved";
    public string ResolutionAction => Report.IsResolved ? "Reopen" : "Resolve";
    public string FlagLabel => Report.IsFlagged ? "Unflag" : "Flag";
    public Color FlagColor => Color.FromArgb(Report.IsFlagged ? "#FCE8DD" : "#F3F7FB");
    public Color SeverityColor => Color.FromArgb(Report.Severity switch
    {
        "High" => "#AC2525",
        "Intermediate" => "#825500",
        _ => "#326246"
    });

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (isSelected == value) return;
            isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Background)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
