using HazardDataApp.Database.Models;

namespace HazardDataApp.Database.Repositories;

public interface IReportRepository
{
    Task<IReadOnlyList<ReportRecord>> GetAllAsync();
    Task<ReportRecord> SetFlaggedAsync(int id, bool isFlagged);
    Task<ReportRecord> SetResolvedAsync(int id, bool isResolved);
    Task<IReadOnlyList<ArticleRecord>> GetArticlesAsync();
    Task<ArticleRecord> AddArticleAsync(string title, string body);
    Task<ArticleRecord> UpdateArticleAsync(long id, string title, string body);
    Task<ArticleRecord> SetArticlePublishedAsync(long id, bool isPublished);
    Task DeleteArticleAsync(long id);
    Task<IReadOnlyList<CampusBuildingRecord>> GetCampusBuildingsAsync();
    Task<CampusBuildingRecord> AddCampusBuildingAsync(CampusBuildingRecord building);
    Task<CampusBuildingRecord> UpdateCampusBuildingAsync(string existingName, CampusBuildingRecord building);
    Task DeleteCampusBuildingAsync(string name);
}

