using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrijimackyApp.Services;
using PrijimackyApp.Models;
using System.Collections.ObjectModel;

namespace PrijimackyApp.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly DatabaseService _database;
    private int _currentUserId;

    [ObservableProperty]
    private string _userName = "Student";

    [ObservableProperty]
    private int _totalXP = 0;

    [ObservableProperty]
    private int _streak = 0;

    [ObservableProperty]
    private int _currentHearts = 5;

    [ObservableProperty]
    private int _maxHearts = 5;

    [ObservableProperty]
    private ObservableCollection<CategoryCard> _categories = new();

    public DashboardViewModel(DatabaseService database)
    {
        _database = database;
    }

    public async Task InitializeAsync()
    {
        _currentUserId = Preferences.Get("CurrentUserId", 0);

        if (_currentUserId == 0)
        {
            await Shell.Current.GoToAsync("OnboardingPage");
            return;
        }

        await LoadUserDataAsync();
        await LoadCategoriesAsync();
    }

    private async Task LoadUserDataAsync()
    {
        var user = await _database.GetUserAsync(_currentUserId);
        if (user != null)
        {
            UserName = user.Name;

            var progress = await _database.GetUserProgressAsync(user.Id, user.ExamType);
            if (progress != null)
            {
                TotalXP = progress.XP;
                Streak = progress.Streak;
            }

            var hearts = await _database.GetHeartsAsync(user.Id);
            if (hearts != null)
            {
                await _database.RegenerateHeartsAsync(user.Id);
                hearts = await _database.GetHeartsAsync(user.Id);
                CurrentHearts = hearts?.CurrentHearts ?? 5;
                MaxHearts = hearts?.MaxHearts ?? 5;
            }
        }
    }

    private async Task LoadCategoriesAsync()
    {
        var user = await _database.GetUserAsync(_currentUserId);
        if (user == null) return;

        Categories.Clear();

        // Math Category
        var mathCompleted = await _database.GetCategoryCompletedLessonsAsync(_currentUserId, user.ExamType, "math");
        Categories.Add(new CategoryCard
        {
            Category = "math",
            Name = "Matematika",
            Icon = "🔢",
            Color = "#3498DB",
            CompletedLessons = mathCompleted,
            TotalLessons = 12,
            Description = "Algebra, geometrie a logika"
        });

        // Czech Category
        var czechCompleted = await _database.GetCategoryCompletedLessonsAsync(_currentUserId, user.ExamType, "czech");
        Categories.Add(new CategoryCard
        {
            Category = "czech",
            Name = "Čeština",
            Icon = "📚",
            Color = "#E74C3C",
            CompletedLessons = czechCompleted,
            TotalLessons = 10,
            Description = "Gramatika, literatura a sloh"
        });

        // English Category
        var englishCompleted = await _database.GetCategoryCompletedLessonsAsync(_currentUserId, user.ExamType, "english");
        Categories.Add(new CategoryCard
        {
            Category = "english",
            Name = "Angličtina",
            Icon = "🌍",
            Color = "#2ECC71",
            CompletedLessons = englishCompleted,
            TotalLessons = 8,
            Description = "Slovní zásoba a gramatika"
        });
    }

    [RelayCommand]
    private async Task OpenCategory(string category)
    {
        await Shell.Current.GoToAsync($"LessonTreePage?category={category}");
    }

    [RelayCommand]
    private async Task RefreshData()
    {
        await LoadUserDataAsync();
        await LoadCategoriesAsync();
    }

    [RelayCommand]
    private async Task ShowHeartsInfo()
    {
        var hearts = await _database.GetHeartsAsync(_currentUserId);
        if (hearts == null) return;

        var now = DateTime.Now;
        var minutesSinceLastRegen = (now - hearts.LastRegenerationAt).TotalMinutes;
        var minutesUntilNextHeart = hearts.MinutesPerHeart - (minutesSinceLastRegen % hearts.MinutesPerHeart);
        var timeUntilNextHeart = TimeSpan.FromMinutes(minutesUntilNextHeart);

        string message = $"Máš {hearts.CurrentHearts} z {hearts.MaxHearts} srdíček.\n\n";

        if (hearts.CurrentHearts < hearts.MaxHearts)
        {
            message += $"Další srdíčko za: {timeUntilNextHeart:mm\\:ss}\n";
            message += $"Regenerace: 1 srdíčko každých {hearts.MinutesPerHeart} minut\n\n";
        }
        else
        {
            message += "Máš plný počet srdíček! ❤️\n\n";
        }

        if (hearts.HeartsCredit > 0)
        {
            message += $"Bonusová srdíčka: {hearts.HeartsCredit}\n\n";
        }

        message += "Srdíčka se odečítají za každou chybnou odpověď v kvízu.";

        // ZMĚNA: Přidat tlačítko pro obchod
        bool openShop = await Shell.Current.DisplayAlert(
            "Srdíčka ❤️",
            message,
            "Otevřít obchod",
            "Zavřít"
        );

        if (openShop)
        {
            await Shell.Current.GoToAsync("ShopPage");
        }
    }
}

public class CategoryCard
{
    public string Category { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public int CompletedLessons { get; set; }
    public int TotalLessons { get; set; }
    public string Description { get; set; } = string.Empty;
    public double Progress => TotalLessons > 0 ? (double)CompletedLessons / TotalLessons : 0;
}
