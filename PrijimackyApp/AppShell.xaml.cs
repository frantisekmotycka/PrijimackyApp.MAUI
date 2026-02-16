using PrijimackyApp.Views;

namespace PrijimackyApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		// Register routes for navigation
		Routing.RegisterRoute("OnboardingPage", typeof(OnboardingPage));
		// DashboardPage is already defined in Shell, don't register twice
		Routing.RegisterRoute("LessonTreePage", typeof(LessonTreePage));
		Routing.RegisterRoute("QuizPage", typeof(QuizPage));
		Routing.RegisterRoute("TestPage", typeof(TestPage));
		Routing.RegisterRoute("ShopPage", typeof(ShopPage));
	}
}
