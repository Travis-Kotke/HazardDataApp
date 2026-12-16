using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace HazardDataApp.Database.Models;

// Table mapping stays in Database; UI never consumes this Supabase model.
[Table("reports")]
public sealed class ReportRecord : BaseModel
{
    [PrimaryKey("id", false)] public int Id { get; set; }
    [Column("title")] public string Title { get; set; } = "";
    [Column("description")] public string Description { get; set; } = "";
    [Column("severity")] public string Severity { get; set; } = "";
    [Column("location")] public string Location { get; set; } = "";
    [Column("is_inside")] public bool IsInside { get; set; }
    [Column("floor")] public string? Floor { get; set; }
    [Column("reported_by")] public string ReportedBy { get; set; } = "";
    [Column("date_reported")] public DateTime DateReported { get; set; }
    [Column("is_resolved")] public bool IsResolved { get; set; }
    [Column("date_resolved")] public DateTime? DateResolved { get; set; }
    [Column("resolution_notes")] public string ResolutionNotes { get; set; } = "";
    [Column("is_published")] public bool Published { get; set; }
    [Column("is_flagged")] public bool IsFlagged { get; set; }
    [Column("photo_url")] public string? PhotoUrl { get; set; }
}

[Table("articles")]
public sealed class ArticleRecord : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("title")]
    public string Title { get; set; } = "";

    [Column("body")]
    public string Body { get; set; } = "";

    [Column("is_published")]
    public bool IsPublished { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}
