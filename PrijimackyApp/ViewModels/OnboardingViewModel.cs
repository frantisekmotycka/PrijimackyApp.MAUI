using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrijimackyApp.Services;

namespace PrijimackyApp.ViewModels;

public partial class OnboardingViewModel : ObservableObject
{
    private readonly DatabaseService _database;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private ExamTypeOption? _selectedExamType;

    public List<ExamTypeOption> ExamTypes { get; } = new()
    {
        new ExamTypeOption { Id = "high-school", Name = "Gymnázium (8-leté)" },
        new ExamTypeOption { Id = "high-school-4", Name = "Gymnázium (4-leté)" },
        new ExamTypeOption { Id = "vocational", Name = "Střední odborná škola" }
    };

    public OnboardingViewModel(DatabaseService database)
    {
        _database = database;
        // Set default exam type
        SelectedExamType = ExamTypes[0];
    }

    [RelayCommand]
    private async Task CompleteOnboarding()
    {
        if (string.IsNullOrWhiteSpace(UserName))
        {
            await Shell.Current.DisplayAlert("Chyba", "Prosím zadejte své jméno", "OK");
            return;
        }

        if (SelectedExamType == null)
        {
            await Shell.Current.DisplayAlert("Chyba", "Prosím vyberte typ školy", "OK");
            return;
        }

        try
        {
            // Create user
            var user = await _database.CreateUserAsync(UserName, SelectedExamType.Id);
            user.OnboardingCompleted = true;
            await _database.UpdateUserAsync(user);

            // Store current user ID in preferences
            Preferences.Set("CurrentUserId", user.Id);

            // Navigate to Dashboard
            await Shell.Current.GoToAsync("///DashboardPage");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Chyba", $"Nepodařilo se vytvořit účet: {ex.Message}", "OK");
        }
    }
}

public class ExamTypeOption
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
