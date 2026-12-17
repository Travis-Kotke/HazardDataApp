namespace HazardDataApp.BusinessLogic.Models;

public sealed class CampusBuilding
{
    public string Name { get; set; } = "";

    public decimal Lat { get; set; }

    public decimal Long { get; set; }

    public long Floors { get; set; }

    public bool Basement { get; set; }

    public string RowColor { get; set; } = "#FFFFFF";
}
