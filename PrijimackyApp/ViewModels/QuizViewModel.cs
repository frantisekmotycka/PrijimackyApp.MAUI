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
        _currentUserId = Preferences.Get("CurrentUserId", 0);
    }

    partial void OnCategoryChanged(string value)
    {
        _ = LoadQuestionsAsync();
    }

    private async Task LoadQuestionsAsync()
    {
        Questions.Clear();

        _currentUserId = Preferences.Get("CurrentUserId", 0);
        if (_currentUserId == 0) return;

        var user = await _database.GetUserAsync(_currentUserId);
        if (user == null) return;

        // Načíst otázky z databáze
        var dbQuestions = await _database.GetQuestionsByLessonAsync(
            user.ExamType,
            Category,
            LessonNumber
        );

        // Převést na QuizQuestion objekty
        foreach (var q in dbQuestions)
        {
            Questions.Add(new QuizQuestion
            {
                Question = q.QuestionText,
                Options = q.Options, // Použije se helper property z Question modelu
                CorrectAnswer = q.CorrectAnswerIndex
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
        else
        {
            // Zkontrolovat, jestli má uživatel Premium
            var user = await _database.GetUserAsync(_currentUserId);
            bool hasPremium = user != null && await _database.CheckAndUpdatePremiumStatusAsync(_currentUserId);

            if (!hasPremium)
            {
                // Deduct heart for wrong answer
                bool heartUsed = await _database.UseHeartAsync(_currentUserId);
                if (!heartUsed)
                {
                    // No hearts left - show alert with shop option
                    bool openShop = await Shell.Current.DisplayAlert(
                        "Došly ti srdíčka",
                        "Nemáš žádná srdíčka. Počkej na jejich regeneraci nebo si můžeš koupit další v obchodě.",
                        "Otevřít obchod",
                        "Zavřít"
                    );

                    if (openShop)
                    {
                        await Shell.Current.GoToAsync("ShopPage");
                    }
                }
            }
            // else: Premium aktivní, srdíčko se neodečítá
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
