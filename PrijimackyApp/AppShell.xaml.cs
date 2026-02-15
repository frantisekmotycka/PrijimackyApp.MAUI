using PrijimackyApp.Views;

namespace PrijimackyApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		// Register routes for navigation
		Routing.RegisterRoute("OnboardingPage", typeof(OnboardingPage));
		Routing.RegisterRoute("DashboardPage", typeof(DashboardPage));
		Routing.RegisterRoute("LessonTreePage", typeof(LessonTreePage));
		Routing.RegisterRoute("QuizPage", typeof(QuizPage));
		Routing.RegisterRoute("TestPage", typeof(TestPage));
	}
}
