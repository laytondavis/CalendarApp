using SQLite;

namespace CalendarApp.Data.Entities;

/// <summary>
/// Database entity for saved locations.
/// </summary>
[Table("Locations")]
public class LocationEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double? Elevation { get; set; }

    [MaxLength(100)]
    public string TimeZoneId { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public bool IsFromGps { get; set; }

    [MaxLength(200)]
    public string? City { get; set; }

    [MaxLength(20)]
    public string? ZipCode { get; set; }

    [MaxLength(200)]
    public string? County { get; set; }

    [MaxLength(200)]
    public string? State { get; set; }

    public DateTime LastUpdatedUtc { get; set; }

    /// <summary>
    /// Optional per-location minimum lunar illumination (percent, 0-100) required at the
    /// opening sunset of a Biblical month. Null = use the global setting.
    /// </summary>
    public double? CrescentThresholdPercent { get; set; }
}
