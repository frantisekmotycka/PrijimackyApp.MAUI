using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrijimackyApp.Services;
using System.Collections.ObjectModel;

namespace PrijimackyApp.ViewModels;

[QueryProperty(nameof(Category), "category")]
[QueryProperty(nameof(LessonNumber), "lesson")]
public partial class QuizViewModel : ObservableObject
{
    private readonly DatabaseService _database;
    private int _currentUserId;

    [ObservableProperty]
    private string _category = string.Empty;

    [ObservableProperty]
    private int _lessonNumber;

    [ObservableProperty]
    private int _currentQuestionIndex = 0;

    [ObservableProperty]
    private int _correctAnswers = 0;

    [ObservableProperty]
    private ObservableCollection<QuizQuestion> _questions = new();

    [ObservableProperty]
    private QuizQuestion? _currentQuestion;

    [ObservableProperty]
    private bool _isAnswered = false;

    [ObservableProperty]
    private bool _quizCompleted = false;

    [ObservableProperty]
    private int _earnedStars = 0;

    public QuizViewModel(DatabaseService database)
    {
        _database = database;
    }

    partial void OnCategoryChanged(string value)
    {
        LoadQuestions();
    }

    private void LoadQuestions()
    {
        // Sample questions - in production, these would come from a database or API
        Questions.Clear();

        if (Category == "math")
        {
            Questions.Add(new QuizQuestion
            {
                Question = "Kolik je 2 + 2?",
                Options = new() { "3", "4", "5", "6" },
                CorrectAnswer = 1
            });
            Questions.Add(new QuizQuestion
            {
                Question = "Kolik je 10 × 5?",
                Options = new() { "15", "50", "55", "100" },
                CorrectAnswer = 1
            });
            Questions.Add(new QuizQuestion
            {
                Question = "Jaký je výsledek 100 ÷ 4?",
                Options = new() { "20", "25", "30", "40" },
                CorrectAnswer = 1
            });
        }
        else if (Category == "czech")
        {
            Questions.Add(new QuizQuestion
            {
                Question = "Které slovo je podstatné jméno?",
                Options = new() { "Běžet", "Dům", "Rychlý", "Dobře" },
                CorrectAnswer = 1
            });
            Questions.Add(new QuizQuestion
            {
                Question = "Kolik samohlásek má čeština?",
                Options = new() { "3", "5", "7", "10" },
                CorrectAnswer = 1
            });
        }
        else if (Category == "english")
        {
            Questions.Add(new QuizQuestion
            {
                Question = "What is the English word for 'pes'?",
                Options = new() { "Cat", "Dog", "Bird", "Fish" },
                CorrectAnswer = 1
            });
            Questions.Add(new QuizQuestion
            {
                Question = "How do you say 'dobrý den' in English?",
                Options = new() { "Goodbye", "Hello", "Thank you", "Please" },
                CorrectAnswer = 1
            });
        }

        if (Questions.Count > 0)
        {
            CurrentQuestion = Questions[0];
        }
    }

    [RelayCommand]
    private async Task SelectAnswer(string answer)
    {
        if (IsAnswered || CurrentQuestion == null || string.IsNullOrEmpty(answer)) return;

        // Find the index of the selected answer
        int answerIndex = CurrentQuestion.Options.IndexOf(answer);
        if (answerIndex == -1) return;

        IsAnswered = true;
        CurrentQuestion.SelectedAnswer = answerIndex;

        if (answerIndex == CurrentQuestion.CorrectAnswer)
        {
            CorrectAnswers++;
            CurrentQuestion.IsCorrect = true;
        }

        await Task.Delay(1500); // Show result for 1.5 seconds

        if (CurrentQuestionIndex < Questions.Count - 1)
        {
            CurrentQuestionIndex++;
            CurrentQuestion = Questions[CurrentQuestionIndex];
            IsAnswered = false;
        }
        else
        {
            await CompleteQuiz();
        }
    }

    private async Task CompleteQuiz()
    {
        _currentUserId = Preferences.Get("CurrentUserId", 0);
        if (_currentUserId == 0) return;

        var user = await _database.GetUserAsync(_currentUserId);
        if (user == null) return;

        // Calculate score and stars
        double accuracy = (double)CorrectAnswers / Questions.Count * 100;
        int stars = accuracy >= 90 ? 3 : accuracy >= 75 ? 2 : accuracy >= 60 ? 1 : 0;
        EarnedStars = stars;

        // Save lesson progress
        await _database.SaveLessonProgressAsync(
            _currentUserId,
            user.ExamType,
            Category,
            LessonNumber,
            stars,
            completed: stars > 0
        );

        // Add XP
        int xpEarned = stars * 20; // 20 XP per star
        await _database.AddXPAsync(_currentUserId, user.ExamType, xpEarned);

        // Update streak
        await _database.UpdateStreakAsync(_currentUserId, user.ExamType);

        QuizCompleted = true;
    }

    [RelayCommand]
    private async Task GoBack()
    {
        await Shell.Current.Navigation.PopAsync();
    }
}

public class QuizQuestion : ObservableObject
{
    public string Question { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int CorrectAnswer { get; set; }
    public int SelectedAnswer { get; set; } = -1;
    public bool IsCorrect { get; set; }
}
