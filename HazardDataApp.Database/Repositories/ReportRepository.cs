using HazardDataApp.Database.Models;

namespace HazardDataApp.Database.Repositories;

internal sealed class ReportRepository(SupabaseConnection connection) : IReportRepository
{
    public async Task<ReportRecord> SetFlaggedAsync(int id, bool isFlagged)
    {
        var client = await connection.GetClientAsync();
        // Patch only this field on this report, preserving unrelated edits.
        var response = await client.From<ReportRecord>()
            .Where(report => report.Id == id)
            .Set(report => report.IsFlagged, isFlagged)
            .Update();
        return response.Models.SingleOrDefault()
            ?? throw new InvalidOperationException("The report could not be updated. It may have been removed, or your account may not have permission.");
    }

    public async Task<ReportRecord> SetResolvedAsync(int id, bool isResolved)
    {
        var client = await connection.GetClientAsync();
        var response = await client.From<ReportRecord>()
            .Where(report => report.Id == id)
            .Set(report => report.IsResolved, isResolved)
            .Set(report => report.DateResolved, isResolved ? DateTime.UtcNow : null)
            .Update();
        return response.Models.SingleOrDefault()
            ?? throw new InvalidOperationException("The report status could not be updated. It may have been removed, or your account may not have permission.");
    }

    public async Task<IReadOnlyList<ReportRecord>> GetAllAsync()
    {
        var client = await connection.GetClientAsync();
        var reports = new List<ReportRecord>();
        const int pageSize = 500;
        // PostgREST limits responses; page through all rows for accurate totals.
        for (var offset = 0; ;)
        {
            var response = await client.From<ReportRecord>()
                .Order("id", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Range(offset, offset + pageSize - 1).Get();
            if (response.Models.Count == 0) break;
            reports.AddRange(response.Models);
            offset += response.Models.Count;
        }
        return reports;
    }

    public async Task<IReadOnlyList<ArticleRecord>> GetArticlesAsync()
    {
        var client = await connection.GetClientAsync();

        var response = await client.From<ArticleRecord>()
            .Order("created_at",
                Supabase.Postgrest.Constants.Ordering.Descending)
            .Get();

        return response.Models;
    }

    public async Task<ArticleRecord> AddArticleAsync(
        string title, string body)
    {
        var client = await connection.GetClientAsync();

        var response = await client.From<ArticleRecord>().Insert(
            new ArticleRecord
            {
                Title = title,
                Body = body,
                IsPublished = false,
                CreatedAt = DateTimeOffset.UtcNow
            });

        return response.Models.Single();
    }

    public async Task<ArticleRecord> UpdateArticleAsync(long id, string title, string body)
    {
        var client = await connection.GetClientAsync();
        // Patch only the editable content, preserving publication status and creation date.
        var response = await client.From<ArticleRecord>()
            .Where(article => article.Id == id)
            .Set(article => article.Title, title)
            .Set(article => article.Body, body)
            .Update();

        return response.Models.SingleOrDefault()
            ?? throw new InvalidOperationException("The article could not be saved. It may have been deleted, or your account may not have permission.");
    }

    public async Task<ArticleRecord> SetArticlePublishedAsync(
        long id, bool isPublished)
    {
        var client = await connection.GetClientAsync();

        var response = await client.From<ArticleRecord>()
            .Where(article => article.Id == id)
            .Set(article => article.IsPublished, isPublished)
            .Update();

        return response.Models.Single();
    }

    public async Task DeleteArticleAsync(long id)
    {
        var client = await connection.GetClientAsync();

        await client.From<ArticleRecord>()
            .Where(article => article.Id == id)
            .Delete();
    }

    public async Task<IReadOnlyList<CampusBuildingRecord>> GetCampusBuildingsAsync()
    {
        var client = await connection.GetClientAsync();
        var response = await client.From<CampusBuildingRecord>()
            .Order("name", Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task<CampusBuildingRecord> AddCampusBuildingAsync(CampusBuildingRecord building)
    {
        var client = await connection.GetClientAsync();
        var response = await client.From<CampusBuildingRecord>().Insert(building);
        return response.Models.Single();
    }

    public async Task<CampusBuildingRecord> UpdateCampusBuildingAsync(
        string existingName, CampusBuildingRecord building)
    {
        var client = await connection.GetClientAsync();
        var response = await client.From<CampusBuildingRecord>()
            .Where(item => item.Name == existingName)
            .Set(item => item.Name, building.Name)
            .Set(item => item.Lat, building.Lat)
            .Set(item => item.Long, building.Long)
            .Set(item => item.Floors, building.Floors)
            .Set(item => item.Basement, building.Basement)
            .Update();
        return response.Models.SingleOrDefault()
            ?? throw new InvalidOperationException("The building could not be saved. It may have been deleted, or your account may not have permission.");
    }

    public async Task DeleteCampusBuildingAsync(string name)
    {
        var client = await connection.GetClientAsync();
        await client.From<CampusBuildingRecord>()
            .Where(building => building.Name == name)
            .Delete();
    }
}
