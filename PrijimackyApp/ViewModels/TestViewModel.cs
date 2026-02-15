using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrijimackyApp.Services;
using PrijimackyApp.Models;
using System.Collections.ObjectModel;

namespace PrijimackyApp.ViewModels;

public partial class TestViewModel : ObservableObject
{
    private readonly DatabaseService _database;

    [ObservableProperty]
    private string _testOutput = "Připraven k testování...";

    [ObservableProperty]
    private ObservableCollection<string> _users = new();

    public TestViewModel(DatabaseService database)
    {
        _database = database;
    }

    [RelayCommand]
    private async Task TestCreateUser()
    {
        try
        {
            var user = await _database.CreateUserAsync(
                name: "Jan Novák",
                examType: "high-school",
                authMethod: "manual"
            );

            TestOutput = $"✅ Uživatel vytvořen:\nID: {user.Id}\nJméno: {user.Name}\nTyp zkoušky: {user.ExamType}";
            await LoadUsers();
        }
        catch (Exception ex)
        {
            TestOutput = $"❌ Chyba: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task TestAddXP()
    {
        try
        {
            var users = await _database.GetAllUsersAsync();
            if (users.Count == 0)
            {
                TestOutput = "❌ Nejprve vytvořte uživatele";
                return;
            }

            var user = users.First();
            await _database.AddXPAsync(user.Id, user.ExamType, 50);

            var progress = await _database.GetUserProgressAsync(user.Id, user.ExamType);
            TestOutput = $"✅ XP přidáno!\nCelkové XP: {progress?.XP}";
        }
        catch (Exception ex)
        {
            TestOutput = $"❌ Chyba: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task TestSaveLesson()
    {
        try
        {
            var users = await _database.GetAllUsersAsync();
            if (users.Count == 0)
            {
                TestOutput = "❌ Nejprve vytvořte uživatele";
                return;
            }

            var user = users.First();
            await _database.SaveLessonProgressAsync(
                userId: user.Id,
                examType: user.ExamType,
                category: "math",
                lessonNumber: 1,
                stars: 3,
                completed: true
            );

            var lessons = await _database.GetAllLessonsProgressAsync(user.Id, user.ExamType);
            TestOutput = $"✅ Lekce uložena!\nPočet dokončených lekcí: {lessons.Count}";
        }
        catch (Exception ex)
        {
            TestOutput = $"❌ Chyba: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task TestUseHeart()
    {
        try
        {
            var users = await _database.GetAllUsersAsync();
            if (users.Count == 0)
            {
                TestOutput = "❌ Nejprve vytvořte uživatele";
                return;
            }

            var user = users.First();
            var success = await _database.UseHeartAsync(user.Id);

            if (success)
            {
                var hearts = await _database.GetHeartsAsync(user.Id);
                TestOutput = $"✅ Srdce použito!\nZbývající srdce: {hearts?.CurrentHearts}\nKredit srdcí: {hearts?.HeartsCredit}";
            }
            else
            {
                TestOutput = "❌ Žádná srdce k dispozici!";
            }
        }
        catch (Exception ex)
        {
            TestOutput = $"❌ Chyba: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task TestRegenerateHearts()
    {
        try
        {
            var users = await _database.GetAllUsersAsync();
            if (users.Count == 0)
            {
                TestOutput = "❌ Nejprve vytvořte uživatele";
                return;
            }

            var user = users.First();
            await _database.RegenerateHeartsAsync(user.Id);

            var hearts = await _database.GetHeartsAsync(user.Id);
            TestOutput = $"✅ Srdce regenerována!\nAktuální srdce: {hearts?.CurrentHearts}/{hearts?.MaxHearts}";
        }
        catch (Exception ex)
        {
            TestOutput = $"❌ Chyba: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task LoadUsers()
    {
        try
        {
            var users = await _database.GetAllUsersAsync();
            Users.Clear();

            foreach (var user in users)
            {
                var progress = await _database.GetUserProgressAsync(user.Id, user.ExamType);
                var hearts = await _database.GetHeartsAsync(user.Id);
                var completedLessons = await _database.GetTotalCompletedLessonsAsync(user.Id, user.ExamType);

                Users.Add($"{user.Name} | XP: {progress?.XP} | Série: {progress?.Streak} | ❤️ {hearts?.CurrentHearts} | Lekce: {completedLessons}");
            }

            TestOutput = $"✅ Načteno {users.Count} uživatelů";
        }
        catch (Exception ex)
        {
            TestOutput = $"❌ Chyba: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ClearDatabase()
    {
        try
        {
            await _database.ClearAllDataAsync();
            Users.Clear();
            TestOutput = "✅ Databáze vymazána!";
        }
        catch (Exception ex)
        {
            TestOutput = $"❌ Chyba: {ex.Message}";
        }
    }
}
