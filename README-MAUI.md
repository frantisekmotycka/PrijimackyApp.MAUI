# 🎓 Přijímačky - .NET MAUI Application

Kompletní přepis webové aplikace do .NET MAUI s SQLite databází pro mobilní a desktopové platformy.

## 📋 Přehled

Cross-platform mobilní aplikace pro přípravu na přijímací zkoušky:
- **Android** (API 21+)
- **iOS** (11.0+)
- **Windows** (10.0.17763.0+)
- **macOS** (Catalyst)

## 🏗️ Architektura

### Technologie
- **.NET 8.0** - Latest framework
- **MAUI** - Cross-platform UI
- **SQLite** - Lokální databáze (místo localStorage)
- **MVVM** - Model-View-ViewModel pattern
- **CommunityToolkit.Mvvm** - MVVM helpers

### Databázové modely (místo JSON)

```
Users
├── Id (PK)
├── Name
├── Email
├── ExamType
├── AuthMethod
└── OnboardingCompleted

UserProgress (per exam type)
├── Id (PK)
├── UserId (FK)
├── ExamType
├── XP
├── Streak
└── TotalLessonsCompleted

LessonProgress
├── Id (PK)
├── UserId (FK)
├── ExamType
├── Category
├── LessonNumber
├── Completed
├── Stars (0-3)
└── Attempts

Hearts
├── UserId (PK)
├── CurrentLives (5 max)
├── HeartsCredit
└── LastLivesUpdate

Premium
├── UserId (PK)
├── IsPremium
├── PremiumType
└── ExpiryDate

Questions
├── Id (PK)
├── ExamType
├── Category
├── LessonNumber
├── QuestionText
├── Options (A-D)
├── CorrectAnswer
└── Explanation

QuizAttempts (history)
└── Score, Accuracy, XPEarned...
```

## 📁 Struktura projektu

```
PrijimackyApp.MAUI/
├── Models/
│   ├── DatabaseModels.cs          # SQLite entity models
│   └── ViewModels/                # Data models for views
├── Services/
│   ├── DatabaseService.cs         # SQLite CRUD operations
│   ├── AuthService.cs             # Google/Facebook OAuth
│   └── SyncService.cs             # Cloud sync (optional)
├── ViewModels/
│   ├── MainViewModel.cs           # Home screen
│   ├── OnboardingViewModel.cs     # First-time setup
│   ├── QuizViewModel.cs           # Quiz logic
│   ├── ProfileViewModel.cs        # User profile
│   ├── HeartsViewModel.cs         # Hearts shop
│   └── ExamSwitcherViewModel.cs   # Exam type switching
├── Views/
│   ├── MainPage.xaml              # Home screen
│   ├── OnboardingPage.xaml        # Onboarding flow
│   ├── QuizPage.xaml              # Quiz interface
│   ├── ProfilePage.xaml           # User profile
│   ├── HeartsPage.xaml            # Hearts management
│   └── LessonTreePage.xaml        # Lesson tree view
├── Resources/
│   ├── Fonts/                     # Custom fonts
│   ├── Images/                    # Icons, graphics
│   └── Styles/                    # XAML styles
├── Platforms/
│   ├── Android/
│   ├── iOS/
│   ├── Windows/
│   └── MacCatalyst/
├── MauiProgram.cs                 # DI registration
├── App.xaml                       # App resources
├── AppShell.xaml                  # Shell navigation
└── PrijimackyApp.MAUI.csproj     # Project file
```

## 🚀 Instalace a spuštění

### Požadavky
```bash
# Windows
- Visual Studio 2022 (17.8+)
- .NET 8.0 SDK
- MAUI Workload

# macOS
- Visual Studio for Mac 2022 (17.6+)
- Xcode 15+
- .NET 8.0 SDK
```

### Instalace MAUI Workload
```bash
dotnet workload install maui
```

### Build a spuštění
```bash
# Restore packages
dotnet restore

# Build
dotnet build

# Run na Android
dotnet build -t:Run -f net8.0-android

# Run na iOS
dotnet build -t:Run -f net8.0-ios

# Run na Windows
dotnet build -t:Run -f net8.0-windows10.0.19041.0
```

## 💾 Migrace z Web App

### localStorage → SQLite

**Web (JavaScript):**
```javascript
localStorage.setItem('userXP', '1250');
localStorage.setItem('lessonProgress', JSON.stringify({...}));
```

**MAUI (C#):**
```csharp
await _database.UpdateProgressAsync(new UserProgress 
{ 
    UserId = 1, 
    ExamType = "high-school",
    XP = 1250 
});

await _database.UpdateLessonProgressAsync(new LessonProgress 
{ 
    UserId = 1,
    ExamType = "high-school",
    Category = "math",
    LessonNumber = 1,
    Completed = true,
    Stars = 3
});
```

### JSON otázky → SQLite

**Web:**
```javascript
const questionsDatabase = {
  "high-school": {
    math: {
      1: [{question: "...", options: [...]}]
    }
  }
};
```

**MAUI:**
```csharp
await _database.InsertAsync(new Question
{
    ExamType = "high-school",
    Category = "math",
    LessonNumber = 1,
    QuestionText = "Řeš rovnici: 2x + 5 = 13",
    OptionA = "x = 3",
    OptionB = "x = 4",
    OptionC = "x = 5",
    OptionD = "x = 6",
    CorrectAnswer = 1,
    Explanation = "2x = 8, x = 4"
});
```

## 🔄 Dependency Injection

```csharp
// MauiProgram.cs
builder.Services.AddSingleton<DatabaseService>();
builder.Services.AddSingleton<MainViewModel>();
builder.Services.AddTransient<QuizViewModel>();

// Usage in View
public MainPage(MainViewModel viewModel)
{
    InitializeComponent();
    BindingContext = viewModel;
}
```

## 🎨 XAML Styling (místo CSS)

**Web CSS:**
```css
.category-card {
    background: linear-gradient(135deg, #FF6B35, #FFA94D);
    border-radius: 16px;
    padding: 20px;
}
```

**MAUI XAML:**
```xml
<Frame BackgroundColor="#FF6B35" 
       CornerRadius="16" 
       Padding="20">
    <LinearGradientBrush StartPoint="0,0" EndPoint="1,1">
        <GradientStop Color="#FF6B35" Offset="0.0" />
        <GradientStop Color="#FFA94D" Offset="1.0" />
    </LinearGradientBrush>
</Frame>
```

## 📱 Navigace (místo DOM manipulation)

**Web:**
```javascript
document.getElementById('mainContent').style.display = 'block';
document.getElementById('quizScreen').style.display = 'none';
```

**MAUI Shell:**
```csharp
// AppShell.xaml routes
await Shell.Current.GoToAsync("//MainPage");
await Shell.Current.GoToAsync("//Quiz", parameters);
await Shell.Current.GoToAsync(".."); // Go back
```

## 🔐 Autentizace

### Google Sign-In
```csharp
// Services/AuthService.cs
public async Task<User> SignInWithGoogleAsync()
{
    // Use MSAL or Google.Apis.Auth
    var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(...);
    
    var user = new User
    {
        Name = credential.Name,
        Email = credential.Email,
        AuthMethod = "google"
    };
    
    return await _database.CreateUserAsync(user);
}
```

### Facebook Sign-In
```csharp
// TODO: Implement using Xamarin.Essentials.WebAuthenticator
public async Task<User> SignInWithFacebookAsync()
{
    var result = await WebAuthenticator.AuthenticateAsync(
        new Uri("https://www.facebook.com/v18.0/dialog/oauth"),
        new Uri("myapp://callback"));
    
    // Parse access token and get user info
}
```

## ⚡ Performance

### Async/Await (místo callbacks)
**Web:**
```javascript
fetch('/api/data').then(response => {
    console.log(response);
});
```

**MAUI:**
```csharp
var data = await _database.GetUserProgressAsync(userId);
Console.WriteLine(data);
```

### Virtual Lists (místo zobrazení všeho)
```xml
<CollectionView ItemsSource="{Binding Lessons}"
                RemainingItemsThreshold="5"
                RemainingItemsThresholdReachedCommand="{Binding LoadMoreCommand}">
    <CollectionView.ItemTemplate>
        <!-- Lesson template -->
    </CollectionView.ItemTemplate>
</CollectionView>
```

## 🧪 Testování

```csharp
// Tests/DatabaseServiceTests.cs
[Fact]
public async Task CreateUser_ShouldReturnNewUser()
{
    var db = new DatabaseService();
    var user = await db.CreateUserAsync("Jan Novák", "high-school");
    
    Assert.NotNull(user);
    Assert.Equal("Jan Novák", user.Name);
}
```

## 📦 Deployment

### Android
```bash
dotnet publish -f net8.0-android -c Release
# Output: bin/Release/net8.0-android/publish/cz.prijimacky.app-Signed.apk
```

### iOS
```bash
dotnet publish -f net8.0-ios -c Release
# Requires: Apple Developer Account + Provisioning Profile
```

### Windows
```bash
dotnet publish -f net8.0-windows10.0.19041.0 -c Release
# Output: bin/Release/net8.0-windows/publish/PrijimackyApp.msix
```

## 🔄 Data Sync (Optional Future)

```csharp
// Services/SyncService.cs
public async Task SyncToCloudAsync(int userId)
{
    var progress = await _database.GetUserProgressAsync(userId);
    
    // Upload to Firebase/Azure
    await _firestore.Collection("users")
        .Document(userId.ToString())
        .SetAsync(progress);
}

public async Task SyncFromCloudAsync(int userId)
{
    // Download from cloud
    var cloudData = await _firestore.Collection("users")
        .Document(userId.ToString())
        .GetSnapshotAsync();
    
    // Merge with local
    await _database.UpdateProgressAsync(cloudData);
}
```

## 📊 Rozdíly Web vs MAUI

| Feature | Web (HTML/JS) | MAUI (C#/XAML) |
|---------|---------------|----------------|
| **Storage** | localStorage (5MB limit) | SQLite (unlimited) |
| **Offline** | Limited | Full offline support |
| **Performance** | DOM manipulation | Native rendering |
| **Navigation** | Page reloads | Shell navigation |
| **Styling** | CSS | XAML + C# |
| **Data Binding** | Manual | MVVM automatic |
| **Platform** | Browser only | Android/iOS/Windows/Mac |
| **Push Notif** | Limited | Full native support |
| **File Access** | Sandboxed | Full file system |
| **Payments** | Web-based | In-App Purchase APIs |

## 🎯 Migration Checklist

- [x] Database models created
- [x] DatabaseService with CRUD operations
- [x] ViewModels with MVVM pattern
- [x] MainPage with categories
- [ ] OnboardingPage (3 steps)
- [ ] QuizPage with questions
- [ ] LessonTreePage with 5 lessons
- [ ] HeartsPage with shop
- [ ] ProfilePage with settings
- [ ] ExamSwitcher modal
- [ ] Question seeding (600+ questions)
- [ ] Google/Facebook OAuth
- [ ] Premium subscription (In-App Purchase)
- [ ] Analytics integration
- [ ] Crash reporting

## 📝 Next Steps

1. **Import Questions**: Převést `questions-database.js` do SQL INSERT statements
2. **Complete Views**: Dokončit všechny XAML stránky
3. **OAuth Integration**: Implementovat skutečné Google/FB přihlášení
4. **Testing**: Unit tests pro všechny ViewModels
5. **Polish UI**: Animace, transitions, haptic feedback
6. **Store Submission**: Připravit pro Google Play a App Store

## 🆘 Troubleshooting

### SQLite chyby
```bash
# Install SQLite tools
dotnet add package sqlite-net-pcl
dotnet add package SQLitePCLRaw.bundle_green
```

### MAUI Workload issues
```bash
# Uninstall and reinstall
dotnet workload uninstall maui
dotnet workload install maui
```

### Android Emulator
```bash
# List emulators
emulator -list-avds

# Start emulator
emulator -avd Pixel_5_API_33
```

## 📚 Resources

- [.NET MAUI Documentation](https://learn.microsoft.com/en-us/dotnet/maui/)
- [SQLite-net](https://github.com/praeclarum/sqlite-net)
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/)
- [MAUI Samples](https://github.com/dotnet/maui-samples)

---

**Vytvořeno pro migraci z webové aplikace do plnohodnotné cross-platform mobilní aplikace! 🚀**
