using SQLite;

namespace PrijimackyApp.Models;

[Table("Users")]
public class User
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Name { get; set; } = string.Empty;

    public string? Email { get; set; }

    [NotNull]
    public string ExamType { get; set; } = "high-school";

    [NotNull]
    public string AuthMethod { get; set; } = "manual";

    public bool OnboardingCompleted { get; set; } = false;

    public bool HasPremium { get; set; } = false;

    public DateTime? PremiumExpiresAt { get; set; } = null;

    [NotNull]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [NotNull]
    public DateTime LastActiveDate { get; set; } = DateTime.Now;
}
