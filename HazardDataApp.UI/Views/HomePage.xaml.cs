using HazardDataApp.BusinessLogic.Models;
using HazardDataApp.BusinessLogic.Services;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace HazardDataApp.UI.Views;

public partial class HomePage : ContentPage
{
    private readonly IReportService reportService;
    private IReadOnlyList<Report> reports = [];
    private List<ReportRow> visibleRows = [];
    private bool ready;
    private bool busy;
    private bool loaded;
    private bool wideLayout;
    private List<string> locations = [];
    private string? selectedLocation;
    private bool updatingLocations;
    private bool showingReportDetails;

    public HomePage(IReportService reportService)
    {
        InitializeComponent();
        this.reportService = reportService;
        LocationPicker.Items.Add("All locations");
        LocationPicker.SelectedIndex = 0;
        SeverityPicker.ItemsSource = new[] { "All severities", "Low", "Intermediate", "High" };
        ResolutionPicker.ItemsSource = new[] { "All reports", "Unresolved", "Resolved" };
        SeverityPicker.SelectedIndex = 0;
        ResolutionPicker.SelectedIndex = 0;
        FromDatePicker.Date = DateTime.Today.AddDays(-30);
        ToDatePicker.Date = DateTime.Today;
        ready = true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async void OnRefreshClicked(object? sender, EventArgs e) => await LoadAsync();

    private async void OnReportTapped(object? sender, TappedEventArgs e)
    {
        if (busy || showingReportDetails || sender is not View { BindingContext: ReportRow row }) return;
        showingReportDetails = true;
        try { await AppDialogs.ReportDetailsAsync(this, row.Report); }
        finally { showingReportDetails = false; }
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        var selectedRows = visibleRows
            .Where(row => row.IsSelected)
            .Select(row => row.Report)
            .ToList();
        if (selectedRows.Count == 0)
        {
            StatusLabel.Text = "Select one or more table rows before exporting.";
            return;
        }

        var flaggedCount = selectedRows.Count(report => report.IsFlagged);
        var includeFlaggedReports = false;
        if (flaggedCount > 0)
        {
            var includeFlaggedOption = $"Include {flaggedCount} flagged report(s)";
            const string excludeFlaggedOption = "Exclude flagged reports";
            var flaggedChoice = await AppDialogs.ChooseAsync(this,
                "Flagged reports selected",
                includeFlaggedOption,
                excludeFlaggedOption);
            if (flaggedChoice == "Cancel" || flaggedChoice is null) return;
            if (flaggedChoice != includeFlaggedOption && flaggedChoice != excludeFlaggedOption) return;
            includeFlaggedReports = flaggedChoice == includeFlaggedOption;
        }

        var selectedReports = includeFlaggedReports
            ? selectedRows
            : selectedRows.Where(report => !report.IsFlagged).ToList();
        var excludedFlaggedCount = includeFlaggedReports ? 0 : flaggedCount;
        if (selectedReports.Count == 0)
        {
            StatusLabel.Text = "No report was exported because all selected reports were flagged and excluded.";
            return;
        }

        var format = await AppDialogs.ChooseAsync(this, "Choose an export format", "CSV (.csv)", "Excel (.xlsx)");
        if (format is not ("CSV (.csv)" or "Excel (.xlsx)")) return;

        try
        {
            var filePath = format == "CSV (.csv)"
                ? await ReportExporter.ExportCsvAsync(selectedReports)
                : await ReportExporter.ExportExcelAsync(selectedReports);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = $"Hazard reports ({selectedReports.Count})",
                File = new ShareFile(filePath)
            });
            StatusLabel.Text = excludedFlaggedCount > 0
                ? $"Exported {selectedReports.Count} unflagged report(s); excluded {excludedFlaggedCount} flagged report(s)."
                : $"Exported {selectedReports.Count} selected report(s).";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Export failed: {ex.Message}";
        }
    }

    private async Task LoadAsync()
    {
        if (busy) return;
        SetBusy(true);
        StatusLabel.Text = "Loading reports...";
        try
        {
            reports = await reportService.GetReportsAsync();
            UpdateLocations();
            loaded = true;
            ApplyFilters();
        }
        catch (Exception ex)
        {
            StatusLabel.Text = loaded
                ? "Refresh failed. Showing previously loaded reports. Try Refresh again."
                : ex is InvalidOperationException ? ex.Message
                : "Couldn't load reports. Check your connection and try Refresh again.";
            if (!loaded) EmptyLabel.Text = "Reports unavailable. Check your connection and report access, then tap Refresh.";
        }
        finally { SetBusy(false); }
    }

    private void OnFilterChanged(object? sender, EventArgs e)
    {
        if (ready && loaded) ApplyFilters();
    }

    private void UpdateLocations()
    {
        locations = reports
            .Select(report => (report.Location ?? "").Trim())
            .Where(location => location.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(location => location, StringComparer.OrdinalIgnoreCase).ToList();

        // Populate from all loaded reports, so other filters don't remove location choices.
        if (selectedLocation is not null && !locations.Contains(selectedLocation, StringComparer.OrdinalIgnoreCase))
            selectedLocation = null;
        updatingLocations = true;
        try
        {
            // Use the same native dropdown as the other filters, with explicit items.
            LocationPicker.Items.Clear();
            LocationPicker.Items.Add("All locations");
            foreach (var location in locations) LocationPicker.Items.Add(location);
            var selectedIndex = selectedLocation is null ? -1 : locations.FindIndex(location =>
                string.Equals(location, selectedLocation, StringComparison.OrdinalIgnoreCase));
            LocationPicker.SelectedIndex = selectedIndex + 1;
        }
        finally { updatingLocations = false; }
    }

    private void OnLocationChanged(object? sender, EventArgs e)
    {
        if (!ready || updatingLocations) return;
        selectedLocation = LocationPicker.SelectedIndex > 0 ? LocationPicker.SelectedItem as string : null;
        if (loaded) ApplyFilters();
    }

    private void OnDateRangeChanged(object? sender, ToggledEventArgs e)
    {
        if (!ready) return;
        DatesGrid.IsEnabled = e.Value;
        DatesGrid.IsVisible = e.Value;
        if (loaded) ApplyFilters();
    }

    private void OnClearFiltersClicked(object? sender, EventArgs e)
    {
        ready = false;
        TitleEntry.Text = "";
        selectedLocation = null;
        LocationPicker.SelectedIndex = 0;
        SeverityPicker.SelectedIndex = 0;
        ResolutionPicker.SelectedIndex = 0;
        PublishedSwitch.IsToggled = false;
        UseDateRange.IsToggled = false;
        DatesGrid.IsEnabled = false;
        DatesGrid.IsVisible = false;
        ready = true;
        if (loaded) ApplyFilters();
    }

    private void ApplyFilters()
    {
        try
        {
            var filter = new ReportFilter
            {
                Title = TitleEntry.Text ?? "",
                Location = selectedLocation,
                Severity = SeverityPicker.SelectedIndex > 0 ? (string)SeverityPicker.SelectedItem : null,
                IsResolved = ResolutionPicker.SelectedIndex switch { 1 => false, 2 => true, _ => null },
                PublishedOnly = PublishedSwitch.IsToggled,
                FromDate = UseDateRange.IsToggled ? FromDatePicker.Date : null,
                ToDate = UseDateRange.IsToggled ? ToDatePicker.Date : null
            };
            var filtered = filter.Apply(reports);
            visibleRows = filtered.Select((report, index) => new ReportRow(report, index)).ToList();
            ReportsList.ItemsSource = visibleRows;
            ResultsLabel.Text = $"Hazard reports ({filtered.Count} of {reports.Count})";
            EmptyLabel.Text = reports.Count == 0
                ? "No reports are available to your account yet."
                : "No matching reports. Try changing or clearing your filters.";
            StatusLabel.Text = "Reports loaded.";
        }
        catch (ArgumentException ex)
        {
            visibleRows = [];
            ReportsList.ItemsSource = Array.Empty<ReportRow>();
            ResultsLabel.Text = "Invalid date range";
            EmptyLabel.Text = ex.Message;
            StatusLabel.Text = ex.Message;
        }
    }

    private void OnSelectionCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (busy || sender is not CheckBox { BindingContext: ReportRow row }
            || !visibleRows.Contains(row))
            return;

        row.IsSelected = e.Value;
        var selectedCount = visibleRows.Count(visibleRow => visibleRow.IsSelected);
        StatusLabel.Text = $"{selectedCount} report(s) selected.";
    }

    private async void OnFlagClicked(object? sender, EventArgs e)
    {
        if (busy || sender is not ImageButton { BindingContext: ReportRow row }) return;
        SetBusy(true);
        StatusLabel.Text = "Saving flag...";
        try
        {
            var updated = await reportService.SetFlaggedAsync(row.Report.Id, !row.Report.IsFlagged);
            reports = reports.Select(report => report.Id == updated.Id ? updated : report).ToList();
            row.UpdateReport(updated);
            StatusLabel.Text = updated.IsFlagged ? "Report flagged for review." : "Report flag removed.";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex is InvalidOperationException ? ex.Message
                : "Couldn't save the flag. Try again, or check your report update permissions.";
        }
        finally { SetBusy(false); }
    }

    private async void OnResolutionClicked(object? sender, EventArgs e)
    {
        if (busy || sender is not Button { BindingContext: ReportRow row }) return;
        var isResolved = !row.Report.IsResolved;
        SetBusy(true);
        StatusLabel.Text = isResolved ? "Resolving report..." : "Reopening report...";
        try
        {
            var updated = await reportService.SetResolvedAsync(row.Report.Id, isResolved);
            reports = reports.Select(report => report.Id == updated.Id ? updated : report).ToList();
            if ((ResolutionPicker.SelectedIndex == 1 && updated.IsResolved)
                || (ResolutionPicker.SelectedIndex == 2 && !updated.IsResolved))
                ApplyFilters();
            else
                row.UpdateReport(updated);
            StatusLabel.Text = updated.IsResolved ? "Report resolved." : "Report reopened.";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex is InvalidOperationException ? ex.Message
                : "Couldn't update the report status. Try again, or check your report update permissions.";
        }
        finally { SetBusy(false); }
    }

    private void SetBusy(bool value)
    {
        busy = value;
        RefreshButton.IsEnabled = !value;
        ReportsList.IsEnabled = !value;
        FiltersPanel.IsEnabled = !value;
    }

    private void OnBodySizeChanged(object? sender, EventArgs e)
    {
        if (!ready) return;
        var wide = BodyGrid.Width >= 960;
        if (wide != wideLayout || BodyGrid.ColumnDefinitions.Count == 0)
        {
            wideLayout = wide;
            BodyGrid.ColumnDefinitions.Clear();
            BodyGrid.RowDefinitions.Clear();
            BodyGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            if (wide) BodyGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(380)));
            BodyGrid.RowDefinitions.Add(new RowDefinition(wide ? GridLength.Star : GridLength.Auto));
            if (!wide) BodyGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            Grid.SetColumn(FiltersPanel, wide ? 1 : 0);
            Grid.SetRow(ReportsPanel, wide ? 0 : 1);
        }
        FiltersScroll.HeightRequest = wide ? -1 : Math.Min(260, BodyGrid.Height * 0.45);
        TableGrid.WidthRequest = Math.Max(680, wide ? BodyGrid.Width - 400 : BodyGrid.Width - 2);
    }
}
