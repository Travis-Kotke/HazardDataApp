using HazardDataApp.BusinessLogic.Models;
using System.ComponentModel;

namespace HazardDataApp.UI.Views;

// Display-only formatting stays outside the business and database layers.
public sealed class ReportRow(Report report, int index) : INotifyPropertyChanged
{
    private bool isSelected;

    public Report Report { get; private set; } = report;
    public Color Background => IsSelected
        ? Color.FromArgb("#B8E4E8")
        : Color.FromArgb(index % 2 == 0 ? "#F3F7FB" : "#FFFFFF");
    public string PublicLabel => Report.Published ? "Yes" : "No";
    public string StatusLabel => Report.IsResolved ? "Resolved" : "Unresolved";
    public string ResolutionAction => Report.IsResolved ? "Reopen" : "Resolve";
    public string FlagLabel => Report.IsFlagged ? "Unflag" : "Flag";
    public string SelectionAction => IsSelected ? "Selected" : "Select";
    public Color SelectionColor => Color.FromArgb(IsSelected ? "#087E8B" : "#E8F3F5");
    public Color SelectionTextColor => Color.FromArgb(IsSelected ? "#FFFFFF" : "#087E8B");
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
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionAction)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionColor)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionTextColor)));
        }
    }

    public void UpdateReport(Report report)
    {
        if (Report.Id != report.Id)
            throw new ArgumentException("The updated report must match this row.", nameof(report));

        Report = report;
        foreach (var property in new[]
        {
            nameof(Report), nameof(PublicLabel), nameof(StatusLabel),
            nameof(ResolutionAction), nameof(FlagLabel), nameof(FlagColor),
            nameof(SeverityColor)
        })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
