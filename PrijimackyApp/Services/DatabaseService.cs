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
}
