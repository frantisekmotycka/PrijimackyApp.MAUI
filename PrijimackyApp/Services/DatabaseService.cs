using SQLite;
using PrijimackyApp.Models;

namespace PrijimackyApp.Services;

public class DatabaseService
{
    private readonly SQLiteAsyncConnection _database;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized = false;

    public DatabaseService(string dbPath)
    {
        _database = new SQLiteAsyncConnection(dbPath);
    }

    private async Task InitializeDatabaseAsync()
    {
        if (_initialized)
            return;

        await _initLock.WaitAsync();
        try
        {
            if (_initialized)
                return;

            await _database.CreateTableAsync<User>();
            await _database.CreateTableAsync<UserProgress>();
            await _database.CreateTableAsync<LessonProgress>();
            await _database.CreateTableAsync<Hearts>();
            await _database.CreateTableAsync<Question>();

            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    // ==================== USER OPERATIONS ====================

    public async Task<User?> GetUserAsync(int userId)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<User>()
            .Where(u => u.Id == userId)
            .FirstOrDefaultAsync();
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<User>()
            .Where(u => u.Email == email)
            .FirstOrDefaultAsync();
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        await InitializeDatabaseAsync();
        return await _database.Table<User>().ToListAsync();
    }

    public async Task<User> CreateUserAsync(string name, string examType, string authMethod = "manual", string? email = null)
    {
        await InitializeDatabaseAsync();
        var user = new User
        {
            Name = name,
            Email = email,
            ExamType = examType,
            AuthMethod = authMethod,
            OnboardingCompleted = false,
            CreatedAt = DateTime.Now,
            LastActiveDate = DateTime.Now
        };

        await _database.InsertAsync(user);

        // Create default progress and hearts for the user
        await CreateDefaultProgressAsync(user.Id, examType);
        await CreateDefaultHeartsAsync(user.Id);

        return user;
    }

    public async Task<int> UpdateUserAsync(User user)
    {
        await InitializeDatabaseAsync();
        user.LastActiveDate = DateTime.Now;
        return await _database.UpdateAsync(user);
    }

    public async Task<int> DeleteUserAsync(int userId)
    {
        await InitializeDatabaseAsync();
        // Delete all related data
        await _database.ExecuteAsync("DELETE FROM UserProgress WHERE UserId = ?", userId);
        await _database.ExecuteAsync("DELETE FROM LessonProgress WHERE UserId = ?", userId);
        await _database.ExecuteAsync("DELETE FROM Hearts WHERE UserId = ?", userId);

        return await _database.ExecuteAsync("DELETE FROM Users WHERE Id = ?", userId);
    }

    // ==================== USER PROGRESS OPERATIONS ====================

    public async Task<UserProgress?> GetUserProgressAsync(int userId, string examType)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<UserProgress>()
            .Where(p => p.UserId == userId && p.ExamType == examType)
            .FirstOrDefaultAsync();
    }

    public async Task<List<UserProgress>> GetAllUserProgressAsync(int userId)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<UserProgress>()
            .Where(p => p.UserId == userId)
            .ToListAsync();
    }

    private async Task CreateDefaultProgressAsync(int userId, string examType)
    {
        var progress = new UserProgress
        {
            UserId = userId,
            ExamType = examType,
            XP = 0,
            Streak = 0,
            TotalLessonsCompleted = 0,
            LastLessonDate = DateTime.Now
        };

        await _database.InsertAsync(progress);
    }

    public async Task<int> UpdateProgressAsync(UserProgress progress)
    {
        await InitializeDatabaseAsync();
        return await _database.UpdateAsync(progress);
    }

    public async Task AddXPAsync(int userId, string examType, int xpToAdd)
    {
        await InitializeDatabaseAsync();
        var progress = await GetUserProgressAsync(userId, examType);
        if (progress != null)
        {
            progress.XP += xpToAdd;
            progress.LastLessonDate = DateTime.Now;
            await UpdateProgressAsync(progress);
        }
    }

    public async Task UpdateStreakAsync(int userId, string examType)
    {
        await InitializeDatabaseAsync();
        var progress = await GetUserProgressAsync(userId, examType);
        if (progress != null)
        {
            var today = DateTime.Today;
            var lastLesson = progress.LastLessonDate.Date;
            var daysDifference = (today - lastLesson).Days;

            if (daysDifference == 0)
            {
                // Already practiced today, no change
            }
            else if (daysDifference == 1)
            {
                // Consecutive day, increment streak
                progress.Streak++;
            }
            else
            {
                // Streak broken, reset to 1
                progress.Streak = 1;
            }

            progress.LastLessonDate = DateTime.Now;
            await UpdateProgressAsync(progress);
        }
    }

    // ==================== LESSON PROGRESS OPERATIONS ====================

    public async Task<LessonProgress?> GetLessonProgressAsync(int userId, string examType, string category, int lessonNumber)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<LessonProgress>()
            .Where(l => l.UserId == userId
                     && l.ExamType == examType
                     && l.Category == category
                     && l.LessonNumber == lessonNumber)
            .FirstOrDefaultAsync();
    }

    public async Task<List<LessonProgress>> GetCategoryProgressAsync(int userId, string examType, string category)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<LessonProgress>()
            .Where(l => l.UserId == userId && l.ExamType == examType && l.Category == category)
            .OrderBy(l => l.LessonNumber)
            .ToListAsync();
    }

    public async Task<List<LessonProgress>> GetAllLessonsProgressAsync(int userId, string examType)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<LessonProgress>()
            .Where(l => l.UserId == userId && l.ExamType == examType)
            .ToListAsync();
    }

    public async Task<int> SaveLessonProgressAsync(int userId, string examType, string category, int lessonNumber, int stars, bool completed)
    {
        await InitializeDatabaseAsync();
        var existing = await GetLessonProgressAsync(userId, examType, category, lessonNumber);

        if (existing != null)
        {
            // Update existing progress
            existing.Attempts++;
            existing.Stars = Math.Max(existing.Stars, stars); // Keep best stars
            existing.Completed = completed || existing.Completed;
            existing.LastAttemptDate = DateTime.Now;

            if (completed && !existing.Completed)
            {
                existing.CompletedAt = DateTime.Now;
            }

            return await _database.UpdateAsync(existing);
        }
        else
        {
            // Create new progress
            var progress = new LessonProgress
            {
                UserId = userId,
                ExamType = examType,
                Category = category,
                LessonNumber = lessonNumber,
                Completed = completed,
                Stars = stars,
                Attempts = 1,
                CompletedAt = completed ? DateTime.Now : null,
                LastAttemptDate = DateTime.Now
            };

            return await _database.InsertAsync(progress);
        }
    }

    // ==================== HEARTS OPERATIONS ====================

    public async Task<Hearts?> GetHeartsAsync(int userId)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<Hearts>()
            .Where(h => h.UserId == userId)
            .FirstOrDefaultAsync();
    }

    private async Task CreateDefaultHeartsAsync(int userId)
    {
        var hearts = new Hearts
        {
            UserId = userId,
            CurrentHearts = 5,
            MaxHearts = 5,
            HeartsCredit = 0,
            LastHeartLostAt = DateTime.Now,
            LastRegenerationAt = DateTime.Now,
            MinutesPerHeart = 30
        };

        await _database.InsertAsync(hearts);
    }

    public async Task<int> UpdateHeartsAsync(Hearts hearts)
    {
        await InitializeDatabaseAsync();
        return await _database.UpdateAsync(hearts);
    }

    public async Task<bool> UseHeartAsync(int userId)
    {
        await InitializeDatabaseAsync();
        var hearts = await GetHeartsAsync(userId);
        if (hearts == null) return false;

        if (hearts.CurrentHearts > 0)
        {
            hearts.CurrentHearts--;
            hearts.LastHeartLostAt = DateTime.Now;
            await UpdateHeartsAsync(hearts);
            return true;
        }
        else if (hearts.HeartsCredit > 0)
        {
            hearts.HeartsCredit--;
            await UpdateHeartsAsync(hearts);
            return true;
        }

        return false; // No hearts available
    }

    public async Task RegenerateHeartsAsync(int userId)
    {
        await InitializeDatabaseAsync();
        var hearts = await GetHeartsAsync(userId);
        if (hearts == null || hearts.CurrentHearts >= hearts.MaxHearts) return;

        var now = DateTime.Now;
        var minutesSinceLastRegen = (now - hearts.LastRegenerationAt).TotalMinutes;
        var heartsToRegenerate = (int)(minutesSinceLastRegen / hearts.MinutesPerHeart);

        if (heartsToRegenerate > 0)
        {
            hearts.CurrentHearts = Math.Min(hearts.CurrentHearts + heartsToRegenerate, hearts.MaxHearts);
            hearts.LastRegenerationAt = now;
            await UpdateHeartsAsync(hearts);
        }
    }

    public async Task AddHeartsCreditAsync(int userId, int amount)
    {
        await InitializeDatabaseAsync();
        var hearts = await GetHeartsAsync(userId);
        if (hearts != null)
        {
            hearts.HeartsCredit += amount;
            await UpdateHeartsAsync(hearts);
        }
    }

    // ==================== QUESTION OPERATIONS ====================

    public async Task<List<Question>> GetQuestionsByLessonAsync(string examType, string category, int lessonNumber)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<Question>()
            .Where(q => q.ExamType == examType && q.Category == category && q.LessonNumber == lessonNumber)
            .ToListAsync();
    }

    public async Task<List<Question>> GetAllQuestionsAsync()
    {
        await InitializeDatabaseAsync();
        return await _database.Table<Question>().ToListAsync();
    }

    public async Task<List<Question>> GetQuestionsByCategoryAsync(string category, string examType)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<Question>()
            .Where(q => q.Category == category && q.ExamType == examType)
            .ToListAsync();
    }

    public async Task<Question?> GetQuestionAsync(int questionId)
    {
        await InitializeDatabaseAsync();
        return await _database.Table<Question>()
            .Where(q => q.Id == questionId)
            .FirstOrDefaultAsync();
    }

    public async Task<int> CreateQuestionAsync(Question question)
    {
        await InitializeDatabaseAsync();
        return await _database.InsertAsync(question);
    }

    public async Task<int> UpdateQuestionAsync(Question question)
    {
        await InitializeDatabaseAsync();
        question.UpdatedAt = DateTime.Now;
        return await _database.UpdateAsync(question);
    }

    public async Task<int> DeleteQuestionAsync(int questionId)
    {
        await InitializeDatabaseAsync();
        return await _database.ExecuteAsync("DELETE FROM Questions WHERE Id = ?", questionId);
    }

    public async Task SeedDefaultQuestionsAsync()
    {
        await InitializeDatabaseAsync();

        // Zkontrolovat, jestli už máme otázky
        var existingCount = await _database.Table<Question>().CountAsync();
        if (existingCount > 0) return; // Už máme otázky, neseelujeme

        // Math otázky
        await CreateQuestionAsync(new Question
        {
            Category = "math",
            ExamType = "high-school",
            LessonNumber = 1,
            QuestionText = "Kolik je 2 + 2?",
            Options = new List<string> { "3", "4", "5", "6" },
            CorrectAnswerIndex = 1,
            DifficultyLevel = 1
        });

        await CreateQuestionAsync(new Question
        {
            Category = "math",
            ExamType = "high-school",
            LessonNumber = 1,
            QuestionText = "Kolik je 10 × 5?",
            Options = new List<string> { "15", "50", "55", "100" },
            CorrectAnswerIndex = 1,
            DifficultyLevel = 1
        });

        await CreateQuestionAsync(new Question
        {
            Category = "math",
            ExamType = "high-school",
            LessonNumber = 1,
            QuestionText = "Jaký je výsledek 100 ÷ 4?",
            Options = new List<string> { "20", "25", "30", "40" },
            CorrectAnswerIndex = 1,
            DifficultyLevel = 2
        });

        // Czech otázky
        await CreateQuestionAsync(new Question
        {
            Category = "czech",
            ExamType = "high-school",
            LessonNumber = 1,
            QuestionText = "Které slovo je podstatné jméno?",
            Options = new List<string> { "Běžet", "Dům", "Rychlý", "Dobře" },
            CorrectAnswerIndex = 1,
            DifficultyLevel = 1
        });

        await CreateQuestionAsync(new Question
        {
            Category = "czech",
            ExamType = "high-school",
            LessonNumber = 1,
            QuestionText = "Kolik samohlásek má čeština?",
            Options = new List<string> { "3", "5", "7", "10" },
            CorrectAnswerIndex = 1,
            DifficultyLevel = 2
        });

        // English otázky
        await CreateQuestionAsync(new Question
        {
            Category = "english",
            ExamType = "high-school",
            LessonNumber = 1,
            QuestionText = "What is the English word for 'pes'?",
            Options = new List<string> { "Cat", "Dog", "Bird", "Fish" },
            CorrectAnswerIndex = 1,
            DifficultyLevel = 1
        });

        await CreateQuestionAsync(new Question
        {
            Category = "english",
            ExamType = "high-school",
            LessonNumber = 1,
            QuestionText = "How do you say 'dobrý den' in English?",
            Options = new List<string> { "Goodbye", "Hello", "Thank you", "Please" },
            CorrectAnswerIndex = 1,
            DifficultyLevel = 1
        });
    }

    // ==================== SHOP / PREMIUM OPERATIONS ====================

    public async Task<bool> PurchaseHeartsAsync(int userId, int amount)
    {
        await InitializeDatabaseAsync();
        var hearts = await GetHeartsAsync(userId);
        if (hearts == null) return false;

        hearts.HeartsCredit += amount;
        await UpdateHeartsAsync(hearts);
        return true;
    }

    public async Task<bool> ActivatePremiumAsync(int userId, int durationDays)
    {
        await InitializeDatabaseAsync();
        var user = await GetUserAsync(userId);
        if (user == null) return false;

        user.HasPremium = true;
        user.PremiumExpiresAt = DateTime.Now.AddDays(durationDays);
        await UpdateUserAsync(user);
        return true;
    }

    public async Task<bool> CheckAndUpdatePremiumStatusAsync(int userId)
    {
        await InitializeDatabaseAsync();
        var user = await GetUserAsync(userId);
        if (user == null) return false;

        if (user.HasPremium && user.PremiumExpiresAt.HasValue)
        {
            if (DateTime.Now > user.PremiumExpiresAt.Value)
            {
                user.HasPremium = false;
                await UpdateUserAsync(user);
                return false;
            }
        }

        return user.HasPremium;
    }

    public async Task<bool> RewardAdWatchAsync(int userId)
    {
        // Stejné jako PurchaseHeartsAsync(userId, 1)
        return await PurchaseHeartsAsync(userId, 1);
    }

    // ==================== STATISTICS ====================

    public async Task<int> GetTotalCompletedLessonsAsync(int userId, string examType)
    {
        await InitializeDatabaseAsync();
        return await _database.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM LessonProgress WHERE UserId = ? AND ExamType = ? AND Completed = 1",
            userId, examType);
    }

    public async Task<int> GetCategoryCompletedLessonsAsync(int userId, string examType, string category)
    {
        await InitializeDatabaseAsync();
        return await _database.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM LessonProgress WHERE UserId = ? AND ExamType = ? AND Category = ? AND Completed = 1",
            userId, examType, category);
    }

    // ==================== DATABASE MANAGEMENT ====================

    public async Task ClearAllDataAsync()
    {
        await InitializeDatabaseAsync();
        await _database.DeleteAllAsync<LessonProgress>();
        await _database.DeleteAllAsync<UserProgress>();
        await _database.DeleteAllAsync<Hearts>();
        await _database.DeleteAllAsync<User>();
    }

    public async Task CloseDatabaseAsync()
    {
        await _database.CloseAsync();
    }

    // ==================== DATABASE FILE OPERATIONS ====================

    /// <summary>
    /// Zkopíruje předpřipravenou databázi z Resources/Raw do AppDataDirectory
    /// Volá se pouze pokud databáze ještě neexistuje
    /// </summary>
    public static async Task<bool> CopyDatabaseFromResourcesAsync(string targetPath)
    {
        try
        {
            // Zkontrolovat, jestli databáze už existuje
            if (File.Exists(targetPath))
            {
                return false; // Databáze už existuje, nepřepisujeme
            }

            // Zkopírovat z Resources/Raw do AppDataDirectory
            using var stream = await FileSystem.OpenAppPackageFileAsync(Constants.DatabaseFilename);
            using var fileStream = File.Create(targetPath);
            await stream.CopyToAsync(fileStream);

            return true;
        }
        catch (Exception)
        {
            // Soubor v Resources neexistuje nebo jiná chyba
            return false;
        }
    }

    /// <summary>
    /// Pomocná metoda pro vygenerování předpřipravené databáze
    /// Použijte ji pro vytvoření počátečního prijimacky.db3 souboru
    /// Zavolejte ji manuálně a výsledný soubor zkopírujte do Resources/Raw
    /// </summary>
    public static async Task GenerateInitialDatabaseAsync(string outputPath)
    {
        // Smazat existující soubor pokud existuje
        if (File.Exists(outputPath))
        {
            File.Delete(outputPath);
        }

        // Vytvořit novou databázi
        var db = new SQLiteAsyncConnection(outputPath);

        // Vytvořit tabulky
        await db.CreateTableAsync<User>();
        await db.CreateTableAsync<UserProgress>();
        await db.CreateTableAsync<LessonProgress>();
        await db.CreateTableAsync<Hearts>();
        await db.CreateTableAsync<Question>();

        // Vložit seed data - otázky
        var questions = new List<Question>
        {
            // Math otázky
            new Question
            {
                Category = "math",
                ExamType = "high-school",
                LessonNumber = 1,
                QuestionText = "Kolik je 2 + 2?",
                Options = new List<string> { "3", "4", "5", "6" },
                CorrectAnswerIndex = 1,
                DifficultyLevel = 1
            },
            new Question
            {
                Category = "math",
                ExamType = "high-school",
                LessonNumber = 1,
                QuestionText = "Kolik je 10 × 5?",
                Options = new List<string> { "15", "50", "55", "100" },
                CorrectAnswerIndex = 1,
                DifficultyLevel = 1
            },
            new Question
            {
                Category = "math",
                ExamType = "high-school",
                LessonNumber = 1,
                QuestionText = "Jaký je výsledek 100 ÷ 4?",
                Options = new List<string> { "20", "25", "30", "40" },
                CorrectAnswerIndex = 1,
                DifficultyLevel = 2
            },
            // Czech otázky
            new Question
            {
                Category = "czech",
                ExamType = "high-school",
                LessonNumber = 1,
                QuestionText = "Které slovo je podstatné jméno?",
                Options = new List<string> { "Běžet", "Dům", "Rychlý", "Dobře" },
                CorrectAnswerIndex = 1,
                DifficultyLevel = 1
            },
            new Question
            {
                Category = "czech",
                ExamType = "high-school",
                LessonNumber = 1,
                QuestionText = "Kolik samohlásek má čeština?",
                Options = new List<string> { "3", "5", "7", "10" },
                CorrectAnswerIndex = 1,
                DifficultyLevel = 2
            },
            // English otázky
            new Question
            {
                Category = "english",
                ExamType = "high-school",
                LessonNumber = 1,
                QuestionText = "What is the English word for 'pes'?",
                Options = new List<string> { "Cat", "Dog", "Bird", "Fish" },
                CorrectAnswerIndex = 1,
                DifficultyLevel = 1
            },
            new Question
            {
                Category = "english",
                ExamType = "high-school",
                LessonNumber = 1,
                QuestionText = "How do you say 'dobrý den' in English?",
                Options = new List<string> { "Goodbye", "Hello", "Thank you", "Please" },
                CorrectAnswerIndex = 1,
                DifficultyLevel = 1
            }
        };

        await db.InsertAllAsync(questions);
        await db.CloseAsync();
    }
}
