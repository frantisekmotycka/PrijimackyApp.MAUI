using SQLite;

namespace PrijimackyApp.Models;

[Table("LessonProgress")]
public class LessonProgress
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public int UserId { get; set; }

    [NotNull]
    public string ExamType { get; set; } = "high-school";

    [NotNull]
    public string Category { get; set; } = string.Empty; // math, czech, english

    [NotNull]
    public int LessonNumber { get; set; }

    public bool Completed { get; set; } = false;

    public int Stars { get; set; } = 0; // 0-3

    public int Attempts { get; set; } = 0;

    public DateTime? CompletedAt { get; set; }

    public DateTime LastAttemptDate { get; set; } = DateTime.Now;
}
