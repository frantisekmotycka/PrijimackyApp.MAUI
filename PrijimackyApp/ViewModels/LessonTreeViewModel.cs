using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrijimackyApp.Services;
using System.Collections.ObjectModel;

namespace PrijimackyApp.ViewModels;

[QueryProperty(nameof(Category), "category")]
public partial class LessonTreeViewModel : ObservableObject
{
    private readonly DatabaseService _database;
    private int _currentUserId;

    [ObservableProperty]
    private string _category = string.Empty;

    [ObservableProperty]
    private string _categoryName = string.Empty;

    [ObservableProperty]
    private string _categoryIcon = string.Empty;

    [ObservableProperty]
    private ObservableCollection<LessonItem> _lessons = new();

    public LessonTreeViewModel(DatabaseService database)
    {
        _database = database;
    }

    partial void OnCategoryChanged(string value)
    {
        UpdateCategoryInfo();
        _ = LoadLessonsAsync();
    }

    private void UpdateCategoryInfo()
    {
        (CategoryName, CategoryIcon) = Category switch
        {
            "math" => ("Matematika", "🔢"),
            "czech" => ("Čeština", "📚"),
            "english" => ("Angličtina", "🌍"),
            _ => ("Kategorie", "📖")
        };
    }

    private async Task LoadLessonsAsync()
    {
        _currentUserId = Preferences.Get("CurrentUserId", 0);
        if (_currentUserId == 0) return;

        var user = await _database.GetUserAsync(_currentUserId);
        if (user == null) return;

        Lessons.Clear();

        int totalLessons = Category switch
        {
            "math" => 12,
            "czech" => 10,
            "english" => 8,
            _ => 10
        };

        for (int i = 1; i <= totalLessons; i++)
        {
            var progress = await _database.GetLessonProgressAsync(_currentUserId, user.ExamType, Category, i);

            Lessons.Add(new LessonItem
            {
                LessonNumber = i,
                Title = $"Lekce {i}",
                IsCompleted = progress?.Completed ?? false,
                Stars = progress?.Stars ?? 0,
                IsLocked = i > 1 && !(Lessons[i - 2].IsCompleted) // Lock if previous not completed
            });
        }
    }

    [RelayCommand]
    private async Task StartLesson(int lessonNumber)
    {
        var lesson = Lessons.FirstOrDefault(l => l.LessonNumber == lessonNumber);
        if (lesson == null || lesson.IsLocked)
        {
            await Shell.Current.DisplayAlert("Uzamčeno", "Nejprve dokonči předchozí lekci!", "OK");
            return;
        }

        await Shell.Current.GoToAsync($"QuizPage?category={Category}&lesson={lessonNumber}");
    }
}

public class LessonItem
{
    public int LessonNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int Stars { get; set; }
    public bool IsLocked { get; set; }
    public string StatusIcon => IsLocked ? "🔒" : IsCompleted ? "✅" : "⭕";
    public string StarsDisplay => new string('⭐', Stars);
}
