using SQLite;

namespace PrijimackyApp.Models;

[Table("Hearts")]
public class Hearts
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, Indexed, Unique]
    public int UserId { get; set; }

    public int CurrentHearts { get; set; } = 5; // Default starting hearts

    public int MaxHearts { get; set; } = 5; // Maximum hearts (can be upgraded)

    public int HeartsCredit { get; set; } = 0; // Purchased hearts

    public DateTime LastHeartLostAt { get; set; } = DateTime.Now;

    public DateTime LastRegenerationAt { get; set; } = DateTime.Now;

    // Heart regeneration: 1 heart per 30 minutes
    public int MinutesPerHeart { get; set; } = 30;
}
