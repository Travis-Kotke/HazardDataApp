using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace HazardDataApp.Database.Models;

[Table("campus_buildings")]
public sealed class CampusBuildingRecord : BaseModel
{
    [PrimaryKey("name", false)]
    [Column("name")]
    public string Name { get; set; } = "";

    [Column("Lat")]
    public decimal Lat { get; set; }

    [Column("Long")]
    public decimal Long { get; set; }

    [Column("floors")]
    public long Floors { get; set; }

    [Column("basement")]
    public bool Basement { get; set; }
}
