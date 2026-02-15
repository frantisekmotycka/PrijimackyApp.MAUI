# 🔄 Migration Guide: Web → .NET MAUI

Kompletní průvodce převodem HTML/JavaScript aplikace na .NET MAUI s SQLite.

## 📊 Srovnání architektur

### Data Storage

| Web App | MAUI App |
|---------|----------|
| `localStorage.setItem('key', 'value')` | `await _database.InsertAsync(entity)` |
| `JSON.parse(localStorage.getItem('key'))` | `await _database.Table<T>().ToListAsync()` |
| Max 5-10 MB | Unlimited |
| String only | Typed objects |

### Example: Uložení XP

**Web:**
```javascript
localStorage.setItem('userXP', '1250');
localStorage.setItem('userXP_high-school', '1250');
```

**MAUI:**
```csharp
var progress = new UserProgress 
{ 
    UserId = currentUser.Id,
    ExamType = "high-school",
    XP = 1250
};
await _database.UpdateProgressAsync(progress);
```

## 🗄️ Databázové mapování

### Users Table
```sql
CREATE TABLE Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Email TEXT,
    ExamType TEXT DEFAULT 'high-school',
    AuthMethod TEXT DEFAULT 'manual',
    OnboardingCompleted BOOLEAN DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    LastActiveDate DATETIME DEFAULT CURRENT_TIMESTAMP
);
```

**Místo:**
```javascript
localStorage: {
    userName: "Jan Novák",
    examType: "high-school",
    onboardingCompleted: "true"
}
```

### UserProgress Table (per exam type)
```sql
CREATE TABLE UserProgress (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    ExamType TEXT NOT NULL,
    XP INTEGER DEFAULT 0,
    Streak INTEGER DEFAULT 0,
    TotalLessonsCompleted INTEGER DEFAULT 0,
    FOREIGN KEY (UserId) REFERENCES Users(Id),
    UNIQUE(UserId, ExamType)
);
```

**Místo:**
```javascript
localStorage: {
    'userXP_high-school': '1250',
    'userStreak_high-school': '7',
    'totalLessonsCompleted_high-school': '13'
}
```

### LessonProgress Table
```sql
CREATE TABLE LessonProgress (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    ExamType TEXT NOT NULL,
    Category TEXT NOT NULL,  -- math, czech, english
    LessonNumber INTEGER NOT NULL,
    Completed BOOLEAN DEFAULT 0,
    Stars INTEGER DEFAULT 0,  -- 0-3
    Attempts INTEGER DEFAULT 0,
    FOREIGN KEY (UserId) REFERENCES Users(Id),
    UNIQUE(UserId, ExamType, Category, LessonNumber)
);
```

**Místo:**
```javascript
localStorage: {
    'lessonProgress_high-school': JSON.stringify({
        math: {
            1: {completed: true, stars: 3, attempts: 5}
        }
    })
}
```

## 🎨 UI Migration

### HTML → XAML

**Web HTML:**
```html
<div class="category-card">
    <div class="category-icon">🔢</div>
    <h3>Matematika</h3>
    <p>6 z 12 lekcí hotovo</p>
    <div class="progress-bar">
        <div class="progress-fill" style="width: 50%;"></div>
    </div>
    <button onclick="openLessonTree('math')">Zobrazit lekce</button>
</div>
```

**MAUI XAML:**
```xml
<Frame Style="{StaticResource CardFrame}">
    <StackLayout>
        <Grid ColumnDefinitions="Auto,*">
            <Frame Grid.Column="0" BackgroundColor="#3498DB" Style="{StaticResource CategoryIcon}">
                <Label Text="🔢" FontSize="32"/>
            </Frame>
            <StackLayout Grid.Column="1" VerticalOptions="Center">
                <Label Text="Matematika" Style="{StaticResource SubheadingLabel}"/>
                <Label Text="6 z 12 lekcí hotovo" Style="{StaticResource SecondaryLabel}"/>
            </StackLayout>
        </Grid>
        <ProgressBar Progress="0.5" Margin="0,15,0,0"/>
        <Button Text="Zobrazit lekce →" 
                Style="{StaticResource PrimaryButton}"
                Command="{Binding OpenLessonTreeCommand}"
                CommandParameter="math"/>
    </StackLayout>
</Frame>
```

### CSS → XAML Styles

**Web CSS:**
```css
.primary-btn {
    background: linear-gradient(135deg, #FF6B35, #FFA94D);
    color: white;
    padding: 1rem 2rem;
    border-radius: 12px;
    font-weight: 700;
}
```

**MAUI Style:**
```xml
<Style x:Key="PrimaryButton" TargetType="Button">
    <Setter Property="BackgroundColor" Value="{StaticResource Primary}"/>
    <Setter Property="TextColor" Value="White"/>
    <Setter Property="Padding" Value="20"/>
    <Setter Property="CornerRadius" Value="12"/>
    <Setter Property="FontAttributes" Value="Bold"/>
</Style>
```

## 🔄 JavaScript → C#

### Event Handling

**Web:**
```javascript
document.getElementById('startBtn').addEventListener('click', () => {
    startLesson('math', 1);
});
```

**MAUI:**
```xml
<Button Text="Start" Command="{Binding StartLessonCommand}" CommandParameter="math,1"/>
```

```csharp
[RelayCommand]
public async Task StartLesson(string parameters)
{
    var parts = parameters.Split(',');
    var category = parts[0];
    var lessonNum = int.Parse(parts[1]);
    
    await Shell.Current.GoToAsync($"Quiz?category={category}&lesson={lessonNum}");
}
```

### Data Binding

**Web:**
```javascript
function updateStats() {
    document.getElementById('xp').textContent = xp;
    document.getElementById('streak').textContent = streak;
}
```

**MAUI:**
```xml
<Label Text="{Binding XP, StringFormat='⭐ {0} XP'}"/>
<Label Text="{Binding Streak, StringFormat='🔥 {0}'}"/>
```

```csharp
[ObservableProperty]
private int _xp;

[ObservableProperty]
private int _streak;

// Automatic UI update when properties change!
```

### Navigation

**Web:**
```javascript
function openLessonTree(category) {
    document.getElementById('mainContent').style.display = 'none';
    document.getElementById('lessonTree').style.display = 'block';
}
```

**MAUI:**
```csharp
[RelayCommand]
public async Task OpenLessonTree(string category)
{
    await Shell.Current.GoToAsync("LessonTree", new Dictionary<string, object>
    {
        { "category", category }
    });
}
```

## 📱 Platform-specific Code

### Hearts Regeneration Timer

**Web:**
```javascript
setInterval(() => {
    updateLivesDisplay();
}, 60000); // Every minute
```

**MAUI:**
```csharp
public MainViewModel()
{
    // Use IDispatcherTimer for UI updates
    var timer = Application.Current.Dispatcher.CreateTimer();
    timer.Interval = TimeSpan.FromMinutes(1);
    timer.Tick += async (s, e) => await RegenerateHeartsAsync();
    timer.Start();
}
```

### Local Notifications

**Web:**
```javascript
if ('Notification' in window) {
    Notification.requestPermission();
}
```

**MAUI (via Plugin.LocalNotification):**
```csharp
public async Task ScheduleStreakReminderAsync()
{
    var notification = new NotificationRequest
    {
        NotificationId = 1,
        Title = "Nezapomeň na sérii! 🔥",
        Description = "Dnes jsi ještě netrénoval",
        Schedule = new NotificationRequestSchedule
        {
            NotifyTime = DateTime.Today.AddHours(20)
        }
    };
    
    await LocalNotificationCenter.Current.Show(notification);
}
```

## 🔐 OAuth Migration

### Google Sign-In

**Web (fake):**
```javascript
function signInWithGoogle() {
    // Fake OAuth
    const user = {name: "Jan Novák", email: "jan@gmail.com"};
    localStorage.setItem('authMethod', 'google');
}
```

**MAUI (real):**
```csharp
public async Task<User> SignInWithGoogleAsync()
{
    try
    {
        var result = await WebAuthenticator.AuthenticateAsync(
            new Uri("https://accounts.google.com/o/oauth2/v2/auth"),
            new Uri("com.prijimacky:/oauth"));
        
        var accessToken = result.Properties["access_token"];
        
        // Get user info
        var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", accessToken);
        
        var response = await httpClient.GetStringAsync(
            "https://www.googleapis.com/oauth2/v2/userinfo");
        var userInfo = JsonSerializer.Deserialize<GoogleUserInfo>(response);
        
        // Create user in database
        return await _database.CreateUserAsync(
            userInfo.Name, 
            "high-school", 
            "google", 
            userInfo.Email);
    }
    catch (Exception ex)
    {
        await Shell.Current.DisplayAlert("Chyba", "Přihlášení se nezdařilo", "OK");
        return null;
    }
}
```

## 💳 Payments Migration

### Hearts Purchase

**Web (fake):**
```javascript
function buyHearts(amount) {
    if (confirm(`Koupit ${amount} srdcí?`)) {
        heartsCredit += amount;
        localStorage.setItem('heartsCredit', heartsCredit);
    }
}
```

**MAUI (In-App Purchase):**
```csharp
// Using Plugin.InAppBilling
public async Task<bool> BuyHeartsAsync(int amount)
{
    try
    {
        var billing = CrossInAppBilling.Current;
        var connected = await billing.ConnectAsync();
        
        if (!connected)
            return false;
        
        var productId = amount switch
        {
            10 => "hearts_10",
            100 => "hearts_100",
            500 => "hearts_500",
            _ => throw new ArgumentException()
        };
        
        var purchase = await billing.PurchaseAsync(
            productId, 
            ItemType.InAppPurchase);
        
        if (purchase != null)
        {
            // Update database
            var hearts = await _database.GetHeartsAsync(_currentUser.Id);
            hearts.HeartsCredit += amount;
            await _database.UpdateHeartsAsync(hearts);
            
            return true;
        }
    }
    catch (Exception ex)
    {
        await Shell.Current.DisplayAlert("Chyba", "Nákup se nezdařil", "OK");
    }
    finally
    {
        await CrossInAppBilling.Current.DisconnectAsync();
    }
    
    return false;
}
```

## 📊 Statistics and Analytics

**Web:**
```javascript
// Google Analytics
gtag('event', 'lesson_completed', {
    category: 'math',
    lesson: 1,
    score: 85
});
```

**MAUI (AppCenter / Firebase):**
```csharp
// Microsoft AppCenter
Analytics.TrackEvent("lesson_completed", new Dictionary<string, string>
{
    { "category", "math" },
    { "lesson", "1" },
    { "score", "85" }
});

// OR Firebase Analytics
FirebaseAnalytics.LogEvent("lesson_completed", new Dictionary<string, object>
{
    { "category", "math" },
    { "lesson", 1 },
    { "score", 85 }
});
```

## 🧪 Testing

### Unit Tests

**Web (Jest):**
```javascript
test('calculateStars returns correct stars', () => {
    expect(calculateStars(60)).toBe(1);
    expect(calculateStars(80)).toBe(2);
    expect(calculateStars(100)).toBe(3);
});
```

**MAUI (xUnit):**
```csharp
[Theory]
[InlineData(60, 1)]
[InlineData(80, 2)]
[InlineData(100, 3)]
public void CalculateStars_ReturnsCorrectStars(int accuracy, int expectedStars)
{
    var result = QuizService.CalculateStars(accuracy);
    Assert.Equal(expectedStars, result);
}
```

## 🚀 Deployment

### Build Configuration

**Web:**
```bash
# Just upload HTML/JS/CSS files
npm run build
# → dist/ folder ready for hosting
```

**MAUI:**
```bash
# Android Release
dotnet publish -f net8.0-android -c Release

# iOS Release (requires Mac + Apple Dev Account)
dotnet publish -f net8.0-ios -c Release

# Windows Release
dotnet publish -f net8.0-windows10.0.19041.0 -c Release
```

## ✅ Migration Checklist

### Phase 1: Setup
- [ ] Install .NET 8 SDK
- [ ] Install MAUI workload
- [ ] Create MAUI project
- [ ] Setup SQLite packages

### Phase 2: Data Layer
- [ ] Create database models
- [ ] Implement DatabaseService
- [ ] Migrate localStorage data structure
- [ ] Test CRUD operations

### Phase 3: Business Logic
- [ ] Create ViewModels
- [ ] Implement MVVM commands
- [ ] Port JavaScript functions to C#
- [ ] Setup dependency injection

### Phase 4: UI
- [ ] Convert HTML to XAML
- [ ] Style with XAML resources
- [ ] Implement navigation
- [ ] Add animations

### Phase 5: Features
- [ ] Onboarding flow
- [ ] Quiz system
- [ ] Hearts management
- [ ] Premium subscriptions
- [ ] OAuth integration

### Phase 6: Testing & Polish
- [ ] Unit tests
- [ ] UI tests
- [ ] Performance optimization
- [ ] Accessibility
- [ ] Localization

### Phase 7: Deployment
- [ ] Android build
- [ ] iOS build
- [ ] Windows build
- [ ] Store submission

## 📚 Resources

- [.NET MAUI Docs](https://learn.microsoft.com/dotnet/maui/)
- [SQLite-net GitHub](https://github.com/praeclarum/sqlite-net)
- [MVVM Toolkit](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/)
- [MAUI Samples](https://github.com/dotnet/maui-samples)

---

**Kompletní migrace = Modern, cross-platform, performantní aplikace! 🎉**
