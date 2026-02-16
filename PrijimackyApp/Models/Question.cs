using SQLite;
using System.Text.Json;

namespace PrijimackyApp.Models;

[Table("Questions")]
public class Question
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Category { get; set; } = string.Empty;

    [NotNull]
    public string ExamType { get; set; } = string.Empty;

    public int LessonNumber { get; set; }

    [NotNull]
    public string QuestionText { get; set; } = string.Empty;

    [NotNull]
    public string OptionsJson { get; set; } = string.Empty;

    public int CorrectAnswerIndex { get; set; }

    public int DifficultyLevel { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }

    [Ignore]
    public List<string> Options
    {
        get => string.IsNullOrEmpty(OptionsJson)
            ? new List<string>()
            : JsonSerializer.Deserialize<List<string>>(OptionsJson) ?? new List<string>();
        set => OptionsJson = JsonSerializer.Serialize(value);
    }
}
