using Microsoft.EntityFrameworkCore;
using RandomTaskManager.Data;
using RandomTaskManager.DTOs;
using RandomTaskManager.Models.Enums;
using RandomTaskManager.Services.Interfaces;
using TaskEntity = RandomTaskManager.Models.Entities.Task;
using TaskStatus = RandomTaskManager.Models.Enums.TaskStatus;

namespace RandomTaskManager.Services.Implementations
{
    public class AchievementService : IAchievementService
    {
        private readonly AppDbContext _context;

        public AchievementService(AppDbContext context)
        {
            _context = context;
        }

        // Метод для проверки и разблокировки достижений пользователя после завершения задачи
        public async Task<List<string>> CheckAndUnlockAchievementsAsync(int userId, TaskEntity completedTask)
        {
            var newlyUnlockedTitles = new List<string>();

            // Получаем пользователя с его достижениями
            var user = await _context.Users.Include(u => u.Achievements).FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return newlyUnlockedTitles;

            // Загружаем все выполненные задачи пользователя для подсчёта статистики
            var completedTasks = await _context.Tasks
                .Where(t => t.UserId == userId && t.Status == TaskStatus.Completed)
                .AsNoTracking()
                .ToListAsync();

            int totalCompleted = completedTasks.Count;
            int dayCompleted = completedTasks.Count(t => t.Period == Period.Day);

            // Подсчёт уникальных категорий среди выполненных задач
            int uniqueCategories = completedTasks
                .Where(t => t.CategoryId > 0)
                .Select(t => t.CategoryId)
                .Distinct()
                .Count();

            var allAchievements = await _context.Achievements.ToListAsync();

            // Проверяем каждое достижение и разблокируем, если условия выполнены
            foreach (var achievement in allAchievements)
            {
                if (user.Achievements.Any(a => a.Id == achievement.Id)) continue;

                bool isConditionMet = achievement.Conditions switch
                {
                    "Complete_1" => totalCompleted >= 1,
                    "Complete_3" => totalCompleted >= 3,
                    "Complete_10" => totalCompleted >= 10,
                    "Complete_25" => totalCompleted >= 25,
                    "Complete_50" => totalCompleted >= 50,
                    "Period_Day_5" => dayCompleted >= 5,
                    "Period_Week" => completedTask.Period == Period.Week,
                    "Period_Month_1" => completedTask.Period == Period.Month,
                    "Category_1" => completedTask.CategoryId == 1,
                    "Categories_3" => uniqueCategories >= 3,
                    "Categories_5" => uniqueCategories >= 5,
                    _ => false
                };

                if (isConditionMet)
                {
                    user.Achievements.Add(achievement);
                    newlyUnlockedTitles.Add($"{achievement.Icon} {achievement.Title}");
                }
            }

            // Сохраняем изменения в базе данных, если были разблокированы новые достижения
            if (newlyUnlockedTitles.Any())
            {
                await _context.SaveChangesAsync();
            }

            return newlyUnlockedTitles;
        }

        // Метод для получения профиля пользователя с его достижениями и статистикой
        public async Task<UserProfileDto> GetUserProfileAsync(int userId)
        {
            var user = await _context.Users.Include(u => u.Achievements).AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId) ?? throw new InvalidOperationException("Пользователь не найден.");

            // Получаем все выполненные задачи пользователя для подсчёта статистики
            var completedTasks = await _context.Tasks.Include(t => t.Category).Where(t => t.UserId == userId && t.Status == TaskStatus.Completed).AsNoTracking().ToListAsync();

            int completedCount = completedTasks.Count;
            int dayCount = completedTasks.Count(t => t.Period == Period.Day);
            int weekCount = completedTasks.Count(t => t.Period == Period.Week);
            int monthCount = completedTasks.Count(t => t.Period == Period.Month);
            int totalMinutes = completedTasks.Sum(t => t.DurationMinutes);
            string? favoriteCategory = completedTasks.Where(t => t.Category != null).GroupBy(t => t.Category.Name).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();

            var allAchievements = await _context.Achievements.AsNoTracking().ToListAsync();

            var unlockedIds = user.Achievements.Select(a => a.Id).ToHashSet();

            // Возвращаем DTO профиля пользователя с информацией о достижениях и статистикой
            return new UserProfileDto
            {
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                AvatarUrl = user.AvatarUrl,
                CompletedTasksCount = completedCount,
                DayCompletedCount = dayCount,
                WeekCompletedCount = weekCount,
                MonthCompletedCount = monthCount,
                TotalMinutesSpent = totalMinutes,
                FavoriteCategory = favoriteCategory,
                Achievements = allAchievements.Select(a => new AchievementDto
                {
                    Id = a.Id,
                    Title = a.Title,
                    Description = a.Description,
                    Icon = a.Icon,
                    Type = a.Type.ToString(),
                    IsUnlocked = unlockedIds.Contains(a.Id)
                }).ToList()
            };
        }
    }
}