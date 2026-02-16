using Microsoft.Extensions.Logging;
using PrijimackyApp.Services;
using PrijimackyApp.ViewModels;
using PrijimackyApp.Views;

namespace PrijimackyApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Register Services
		builder.Services.AddSingleton<DatabaseService>(s =>
			new DatabaseService(Constants.DatabasePath));

		// Register ViewModels
		builder.Services.AddTransient<TestViewModel>();
		builder.Services.AddTransient<OnboardingViewModel>();
		builder.Services.AddTransient<DashboardViewModel>();
		builder.Services.AddTransient<LessonTreeViewModel>();
		builder.Services.AddTransient<QuizViewModel>();
		builder.Services.AddTransient<ShopViewModel>();

		// Register Pages
		builder.Services.AddTransient<TestPage>();
		builder.Services.AddTransient<OnboardingPage>();
		builder.Services.AddTransient<DashboardPage>();
		builder.Services.AddTransient<LessonTreePage>();
		builder.Services.AddTransient<QuizPage>();
		builder.Services.AddTransient<ShopPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
