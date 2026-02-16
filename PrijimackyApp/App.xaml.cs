namespace PrijimackyApp;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var shell = new AppShell();

		// Check if user has completed onboarding
		var currentUserId = Preferences.Get("CurrentUserId", 0);
		if (currentUserId == 0)
		{
			// No user found, show onboarding
			shell.CurrentItem = shell.Items[0]; // This will be handled by navigating to OnboardingPage
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				await Task.Delay(100); // Small delay to ensure shell is loaded
				await Shell.Current.GoToAsync("/OnboardingPage");
			});
		}

		return new Window(shell);
	}
}