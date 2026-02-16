using SQLite;
using System.Text.Json;

// Cílová cesta - přímo do Resources/Raw složky MAUI projektu
string outputPath = @"c:\Projects\prijimacky maui - claude\PrijimackyApp.MAUI\PrijimackyApp\Resources\Raw\prijimacky.db3";

Console.WriteLine($"Generuji databázi: {outputPath}");

// Smazat existující soubor pokud existuje
if (File.Exists(outputPath))
{
    File.Delete(outputPath);
    Console.WriteLine("  Smazán starý soubor.");
}

// Vytvořit novou databázi
var db = new SQLiteConnection(outputPath);

// Vytvořit tabulky
db.CreateTable<User>();
db.CreateTable<UserProgress>();
db.CreateTable<LessonProgress>();
db.CreateTable<Hearts>();
db.CreateTable<Question>();

Console.WriteLine("  Tabulky vytvořeny: Users, UserProgress, LessonProgress, Hearts, Questions");

// Vložit seed data - otázky
var questions = new List<Question>
{
    // Math otázky
    new()
    {
        Category = "math",
        ExamType = "high-school",
        LessonNumber = 1,
        QuestionText = "Kolik je 2 + 2?",
        OptionsJson = JsonSerializer.Serialize(new[] { "3", "4", "5", "6" }),
        CorrectAnswerIndex = 1,
        DifficultyLevel = 1
    },
    new()
    {
        Category = "math",
        ExamType = "high-school",
        LessonNumber = 1,
        QuestionText = "Kolik je 10 × 5?",
        OptionsJson = JsonSerializer.Serialize(new[] { "15", "50", "55", "100" }),
        CorrectAnswerIndex = 1,
        DifficultyLevel = 1
    },
    new()
    {
        Category = "math",
        ExamType = "high-school",
        LessonNumber = 1,
        QuestionText = "Jaký je výsledek 100 ÷ 4?",
        OptionsJson = JsonSerializer.Serialize(new[] { "20", "25", "30", "40" }),
        CorrectAnswerIndex = 1,
        DifficultyLevel = 2
    },
    // Czech otázky
    new()
    {
        Category = "czech",
        ExamType = "high-school",
        LessonNumber = 1,
        QuestionText = "Které slovo je podstatné jméno?",
        OptionsJson = JsonSerializer.Serialize(new[] { "Běžet", "Dům", "Rychlý", "Dobře" }),
        CorrectAnswerIndex = 1,
        DifficultyLevel = 1
    },
    new()
    {
        Category = "czech",
        ExamType = "high-school",
        LessonNumber = 1,
        QuestionText = "Kolik samohlásek má čeština?",
        OptionsJson = JsonSerializer.Serialize(new[] { "3", "5", "7", "10" }),
        CorrectAnswerIndex = 1,
        DifficultyLevel = 2
    },
    // English otázky
    new()
    {
        Category = "english",
        ExamType = "high-school",
        LessonNumber = 1,
        QuestionText = "What is the English word for 'pes'?",
        OptionsJson = JsonSerializer.Serialize(new[] { "Cat", "Dog", "Bird", "Fish" }),
        CorrectAnswerIndex = 1,
        DifficultyLevel = 1
    },
    new()
    {
        Category = "english",
        ExamType = "high-school",
        LessonNumber = 1,
        QuestionText = "How do you say 'dobrý den' in English?",
        OptionsJson = JsonSerializer.Serialize(new[] { "Goodbye", "Hello", "Thank you", "Please" }),
        CorrectAnswerIndex = 1,
        DifficultyLevel = 1
    }
};

db.InsertAll(questions);
Console.WriteLine($"  Vloženo {questions.Count} otázek.");

db.Close();

// Ověřit
var fileInfo = new FileInfo(outputPath);
Console.WriteLine($"\nHotovo!");
Console.WriteLine($"  Soubor: {outputPath}");
Console.WriteLine($"  Velikost: {fileInfo.Length} bytes");
Console.WriteLine($"  Otázek: {questions.Count}");

// ==================== MODELY ====================

[Table("Users")]
public class User
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [NotNull] public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    [NotNull] public string ExamType { get; set; } = "high-school";
    [NotNull] public string AuthMethod { get; set; } = "manual";
    public bool OnboardingCompleted { get; set; } = false;
    public bool HasPremium { get; set; } = false;
    public DateTime? PremiumExpiresAt { get; set; } = null;
    [NotNull] public DateTime CreatedAt { get; set; } = DateTime.Now;
    [NotNull] public DateTime LastActiveDate { get; set; } = DateTime.Now;
}

[Table("UserProgress")]
public class UserProgress
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [NotNull] public int UserId { get; set; }
    [NotNull] public string ExamType { get; set; } = string.Empty;
    public int XP { get; set; } = 0;
    public int Streak { get; set; } = 0;
    public int TotalLessonsCompleted { get; set; } = 0;
    public DateTime LastLessonDate { get; set; } = DateTime.Now;
}

[Table("LessonProgress")]
public class LessonProgress
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [NotNull] public int UserId { get; set; }
    [NotNull] public string ExamType { get; set; } = string.Empty;
    [NotNull] public string Category { get; set; } = string.Empty;
    public int LessonNumber { get; set; }
    public bool Completed { get; set; }
    public int Stars { get; set; }
    public int Attempts { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime LastAttemptDate { get; set; } = DateTime.Now;
}

[Table("Hearts")]
public class Hearts
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [NotNull, Unique] public int UserId { get; set; }
    public int CurrentHearts { get; set; } = 5;
    public int MaxHearts { get; set; } = 5;
    public int HeartsCredit { get; set; } = 0;
    public DateTime LastHeartLostAt { get; set; } = DateTime.Now;
    public DateTime LastRegenerationAt { get; set; } = DateTime.Now;
    public int MinutesPerHeart { get; set; } = 30;
}

[Table("Questions")]
public class Question
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [NotNull] public string Category { get; set; } = string.Empty;
    [NotNull] public string ExamType { get; set; } = string.Empty;
    public int LessonNumber { get; set; }
    [NotNull] public string QuestionText { get; set; } = string.Empty;
    [NotNull] public string OptionsJson { get; set; } = string.Empty;
    public int CorrectAnswerIndex { get; set; }
    public int DifficultyLevel { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
}
