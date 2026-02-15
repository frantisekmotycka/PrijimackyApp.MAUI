using SQLite;

namespace PrijimackyApp.Models;

[Table("UserProgress")]
public class UserProgress
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public int UserId { get; set; }

    [NotNull]
    public string ExamType { get; set; } = "high-school";

    public int XP { get; set; } = 0;

    public int Streak { get; set; } = 0;

    public int TotalLessonsCompleted { get; set; } = 0;

    public DateTime LastLessonDate { get; set; } = DateTime.Now;
}
