using PrijimackyApp.Services;

namespace PrijimackyApp;

public partial class App : Application
{
	private readonly DatabaseService _database;

	public App(DatabaseService database)
	{
		InitializeComponent();
		_database = database;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var shell = new AppShell();

		MainThread.BeginInvokeOnMainThread(async () =>
		{
			// Inicializovat databázi (kopírování z Resources nebo seed)
			await InitializeDatabaseAsync();

			// Check if user has completed onboarding
			var currentUserId = Preferences.Get("CurrentUserId", 0);
			if (currentUserId == 0)
			{
				await Task.Delay(100);
				await Shell.Current.GoToAsync("/OnboardingPage");
			}
		});

		return new Window(shell);
	}

	private async Task InitializeDatabaseAsync()
	{
		try
		{
			bool copied = await DatabaseService.CopyDatabaseFromResourcesAsync(Constants.DatabasePath);
			if (!copied)
			{
				await _database.SeedDefaultQuestionsAsync();
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Database init error: {ex.Message}");
		}
	}
}
