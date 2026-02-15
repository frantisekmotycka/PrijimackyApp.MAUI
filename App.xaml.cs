using PrijimackyApp.MAUI.Services;

namespace PrijimackyApp.MAUI;

public partial class App : Application
{
    private readonly DatabaseService _database;
    
    public App(DatabaseService database)
    {
        InitializeComponent();
        _database = database;
        
        MainPage = new AppShell();
        
        // Initialize database and seed questions
        Task.Run(async () =>
        {
            await _database.SeedQuestionsAsync();
        });
    }
}
