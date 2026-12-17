using HazardDataApp.BusinessLogic.Models;
using HazardDataApp.Database.Repositories;
using HazardDataApp.Database.Models;
using System.Globalization;

namespace HazardDataApp.BusinessLogic.Services;

// Business rules and calculations belong here, outside pages and database access.
internal sealed class ReportService(IReportRepository repository) : IReportService
{
    public async Task<IReadOnlyList<Report>> GetReportsAsync()
    {
        var reports = await repository.GetAllAsync();
        return reports.Select(MapReport).ToList();
    }

    public async Task<Report> SetFlaggedAsync(int id, bool isFlagged)
    {
        if (id <= 0) throw new ArgumentException("A valid report is required.", nameof(id));
        return MapReport(await repository.SetFlaggedAsync(id, isFlagged));
    }

    public async Task<Report> SetResolvedAsync(int id, bool isResolved)
    {
        if (id <= 0) throw new ArgumentException("A valid report is required.", nameof(id));
        return MapReport(await repository.SetResolvedAsync(id, isResolved));
    }

    private static Report MapReport(ReportRecord report) => new(
            report.Id, report.Title, report.Description, report.Severity, report.Location,
            report.IsInside, report.Floor, report.ReportedBy, report.DateReported,
            report.IsResolved, report.DateResolved, report.ResolutionNotes,
            report.Published, report.IsFlagged, report.PhotoUrl);

    public async Task<ReportStatistics> GetStatisticsAsync()
    {
        var reports = await repository.GetAllAsync();
        var resolved = reports.Count(report => report.IsResolved);
        return new ReportStatistics(reports.Count, reports.Count - resolved, resolved);
    }

    public async Task<QuickStatsData> GetQuickStatsAsync(int? numberOfDays = null)
    {
        var reports = await repository.GetAllAsync();
        var resolved = reports.Count(report => report.IsResolved);
        var statistics = new ReportStatistics(reports.Count, reports.Count - resolved, resolved);
        var today = DateTime.Today;
        var news = new List<string>();

        var activeLocations = reports
            .Where(report => !string.IsNullOrWhiteSpace(report.Location))
            .GroupBy(report => report.Location.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new { Location = group.Key, Count = group.Count() })
            .OrderByDescending(group => group.Count)
            .ThenBy(group => group.Location, StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToArray();
        if (activeLocations.Length > 0)
        {
            var locationsWithMostIncidents = activeLocations
                .Where(location => location.Count == activeLocations[0].Count)
                .Take(3)
                .ToArray();
            var primaryLocation = locationsWithMostIncidents[0];
            var otherLocations = locationsWithMostIncidents
                .Skip(1)
                .Select(location => location.Location)
                .ToArray();
            var otherLocationsText = otherLocations.Length == 0
                ? ""
                : $" Other locations with the same number: {FormatList(otherLocations)}.";
            var locationText = IsOutdoorLocation(primaryLocation.Location)
                ? "outdoors"
                : $"at {primaryLocation.Location}";
            news.Add(
                $"Most incidents: {FormatReportCount(primaryLocation.Count)} {locationText}." +
                otherLocationsText);
        }

        var datedReports = reports
            .Where(report => report.DateReported != default && report.DateReported.Date <= today)
            .ToArray();
        var hazardousMonth = datedReports
            .GroupBy(report => report.DateReported.Month)
            .Select(group => new
            {
                Month = group.Key,
                Count = group.Count()
            })
            .OrderByDescending(group => group.Count)
            .ThenBy(group => group.Month)
            .FirstOrDefault();

        var busiestDate = datedReports
            .GroupBy(report => report.DateReported.Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
            .OrderByDescending(group => group.Count)
            .ThenByDescending(group => group.Date)
            .FirstOrDefault();
        var hazardousWeek = datedReports
            .GroupBy(report => GetWeekStart(report.DateReported.Date))
            .Select(group => new { Start = group.Key, Count = group.Count() })
            .OrderByDescending(group => group.Count)
            .ThenByDescending(group => group.Start)
            .FirstOrDefault();
        if (busiestDate is not null)
        {
            news.Add(
                $"Most hazardous day: {busiestDate.Date.ToString("MMMM dd, yyyy", CultureInfo.InvariantCulture)} " +
                $"({FormatReportCount(busiestDate.Count)}).");
        }
        if (hazardousWeek is not null)
        {
            var weekEnd = hazardousWeek.Start.AddDays(6);
            news.Add(
                $"Most hazardous week: {hazardousWeek.Start.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}–" +
                $"{weekEnd.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)} " +
                $"({FormatReportCount(hazardousWeek.Count)}).");
        }
        if (hazardousMonth is not null)
            news.Add(
                $"Most hazardous month: {CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(hazardousMonth.Month)} " +
                $"({FormatReportCount(hazardousMonth.Count)}).");
        else if (reports.Count > 0)
            news.Add("Most hazardous month: Unavailable (no report dates).");

        if (news.Count == 0)
            news.Add("Report summary: No accident reports are available yet.");

        var recentReports = reports
            .OrderByDescending(report => report.DateReported)
            .Select(report => new RecentReport(
                report.Id,
                report.Title,
                report.Description,
                report.Location,
                report.Severity,
                report.IsInside,
                report.Floor,
                report.ReportedBy,
                report.DateReported,
                report.IsResolved,
                report.DateResolved,
                report.ResolutionNotes,
                report.Published,
                report.IsFlagged,
                report.PhotoUrl))
            .ToArray();

        var firstDay = numberOfDays.HasValue
            ? today.AddDays(-(numberOfDays.Value - 1))
            : datedReports.Length > 0
                ? datedReports.Min(report => report.DateReported).Date
                : today;
        firstDay = firstDay > today ? today : firstDay;
        var dayCount = Math.Max(1, (today - firstDay).Days + 1);
        var dailyCounts = Enumerable.Range(0, dayCount)
            .Select(offset =>
            {
                var date = firstDay.AddDays(offset);
                var count = reports.Count(report => report.DateReported.Date == date);
                return new DailyReportCount(date, count);
            })
            .ToArray();

        return new QuickStatsData(statistics, news, recentReports, dailyCounts);
    }

    private static string FormatList(IReadOnlyList<string> items) => items.Count switch
    {
        0 => string.Empty,
        1 => items[0],
        2 => $"{items[0]} and {items[1]}",
        _ => $"{string.Join(", ", items.Take(items.Count - 1))}, and {items[^1]}"
    };

    private static string FormatReportCount(int count) =>
        $"{count} {(count == 1 ? "report" : "reports")}";

    private static bool IsOutdoorLocation(string location) =>
        string.Equals(location.Trim(), "Outdoors", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(location.Trim(), "Outside", StringComparison.OrdinalIgnoreCase);

    private static DateTime GetWeekStart(DateTime date) =>
        date.AddDays(-(int)date.DayOfWeek);

    public async Task<IReadOnlyList<Article>> GetArticlesAsync()
    {
        var records = await repository.GetArticlesAsync();

        return records.Select(MapArticle).ToList();
    }

    public async Task<Article> AddArticleAsync(
        string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Article title is required.");

        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Article body is required.");

        var record = await repository.AddArticleAsync(
            title.Trim(), body.Trim());

        return MapArticle(record);
    }

    public async Task<Article> UpdateArticleAsync(long id, string title, string body)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid article ID.");
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Article title is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Article body is required.");

        var record = await repository.UpdateArticleAsync(id, title.Trim(), body.Trim());
        return MapArticle(record);
    }

    public async Task<Article> SetArticlePublishedAsync(long id, bool isPublished)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid article ID.");

        var record = await repository.SetArticlePublishedAsync(
            id, isPublished);

        return MapArticle(record);
    }

    public Task DeleteArticleAsync(long id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid article ID.");

        return repository.DeleteArticleAsync(id);
    }

    public async Task<IReadOnlyList<CampusBuilding>> GetCampusBuildingsAsync()
    {
        var records = await repository.GetCampusBuildingsAsync();
        return records.Select(MapCampusBuilding).ToList();
    }

    public async Task<CampusBuilding> AddCampusBuildingAsync(CampusBuilding building)
    {
        ValidateCampusBuilding(building);
        var name = building.Name.Trim();
        var existingBuildings = await repository.GetCampusBuildingsAsync();
        if (existingBuildings.Any(existing =>
                string.Equals(existing.Name, name, StringComparison.Ordinal)))
            throw new ArgumentException($"A building named '{name}' already exists.", nameof(building));

        var record = await repository.AddCampusBuildingAsync(MapCampusBuildingRecord(building));
        return MapCampusBuilding(record);
    }

    public async Task<CampusBuilding> UpdateCampusBuildingAsync(
        string existingName, CampusBuilding building)
    {
        if (string.IsNullOrWhiteSpace(existingName))
            throw new ArgumentException("A valid building name is required.", nameof(existingName));
        ValidateCampusBuilding(building);
        var record = await repository.UpdateCampusBuildingAsync(
            existingName, MapCampusBuildingRecord(building));
        return MapCampusBuilding(record);
    }

    public Task DeleteCampusBuildingAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A valid building name is required.", nameof(name));
        return repository.DeleteCampusBuildingAsync(name);
    }

    private static void ValidateCampusBuilding(CampusBuilding building)
    {
        ArgumentNullException.ThrowIfNull(building);
        if (string.IsNullOrWhiteSpace(building.Name))
            throw new ArgumentException("Building name is required.", nameof(building));
        if (building.Lat is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(building), "Latitude must be between -90 and 90 degrees.");
        if (building.Long is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(building), "Longitude must be between -180 and 180 degrees.");
        if (building.Floors <= 0)
            throw new ArgumentOutOfRangeException(nameof(building), "Floors must be greater than zero.");
    }

    private static CampusBuilding MapCampusBuilding(
        HazardDataApp.Database.Models.CampusBuildingRecord record) => new()
    {
        Name = record.Name,
        Lat = record.Lat,
        Long = record.Long,
        Floors = record.Floors,
        Basement = record.Basement
    };

    private static HazardDataApp.Database.Models.CampusBuildingRecord MapCampusBuildingRecord(
        CampusBuilding building) => new()
    {
        Name = building.Name.Trim(),
        Lat = building.Lat,
        Long = building.Long,
        Floors = building.Floors,
        Basement = building.Basement
    };

    private static Article MapArticle(HazardDataApp.Database.Models.ArticleRecord record)
    {
        return new Article
        {
            Id = record.Id,
            Title = record.Title,
            Body = record.Body,
            IsPublished = record.IsPublished,
            CreatedAt = record.CreatedAt
        };
    }

}
