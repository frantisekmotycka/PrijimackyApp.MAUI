using PrijimackyApp.MAUI.Views;

namespace PrijimackyApp.MAUI;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        
        // Register routes for navigation
        Routing.RegisterRoute("Onboarding", typeof(OnboardingPage));
        Routing.RegisterRoute("Quiz", typeof(QuizPage));
        Routing.RegisterRoute("Profile", typeof(ProfilePage));
        Routing.RegisterRoute("HeartsShop", typeof(HeartsPage));
        Routing.RegisterRoute("LessonTree", typeof(LessonTreePage));
        Routing.RegisterRoute("ExamSwitcher", typeof(ExamSwitcherPage));
    }
}
