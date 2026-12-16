using HazardDataApp.BusinessLogic.Models;

namespace HazardDataApp.UI.Views;

public static class AppDialogs
{
    private static readonly SemaphoreSlim dialogGate = new(1, 1);

    // Stats uses a summary model; both pages share the same details presentation.
    public static Task ReportDetailsAsync(Page owner, RecentReport report) =>
        ReportDetailsAsync(owner, new Report(report.Id, report.Title, report.Description,
            report.Severity, report.Location, report.IsInside, report.Floor, report.ReportedBy,
            report.DateReported, report.IsResolved, report.DateResolved, report.ResolutionNotes,
            report.Published, report.IsFlagged, report.PhotoUrl));

    public static async Task ReportDetailsAsync(Page owner, Report report)
    {
        static string OrDefault(string? value, string fallback = "Not specified") =>
            string.IsNullOrWhiteSpace(value) ? fallback : value;

        var details =
            $"Description: {OrDefault(report.Description, "No description provided.")}\n\n" +
            $"Location: {OrDefault(report.Location)} ({(report.IsInside ? "Inside" : "Outside")})\n" +
            $"Floor: {OrDefault(report.Floor)}\n" +
            $"Severity: {OrDefault(report.Severity)}\n" +
            $"Reported: {report.DateReported:f}\n" +
            $"Status: {(report.IsResolved ? "Resolved" : "Unresolved")}\n" +
            $"Date resolved: {(report.DateResolved is { } resolved ? resolved.ToString("f") : "Not specified")}\n" +
            $"Resolution: {OrDefault(report.ResolutionNotes, "No resolution notes.")}\n" +
            $"Public: {(report.Published ? "Yes" : "No")}\n" +
            $"Flagged: {(report.IsFlagged ? "Yes" : "No")}";

        await ShowAsync(owner, new AppDialogPage(OrDefault(report.Title, "Report details"),
            details, "Close", showPhoto: true, photoUrl: report.PhotoUrl));
    }

    public static async Task AlertAsync(Page owner, string title, string message, string accept = "OK") =>
        await ShowAsync(owner, new AppDialogPage(title, message, accept));

    public static async Task<bool> ConfirmAsync(Page owner, string title, string message,
        string accept, string cancel, bool destructive = false) =>
        await ShowAsync(owner, new AppDialogPage(title, message, accept, cancel, destructive: destructive)) == accept;

    public static Task<string?> ChooseAsync(Page owner, string title, params string[] choices) =>
        ShowAsync(owner, new AppDialogPage(title, "", cancel: "Cancel", choices: choices));

    private static async Task<string?> ShowAsync(Page owner, AppDialogPage dialog)
    {
        await dialogGate.WaitAsync();
        try
        {
            await owner.Navigation.PushModalAsync(dialog, animated: false);
            return await dialog.Result;
        }
        finally { dialogGate.Release(); }
    }
}
