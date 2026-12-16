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

        public async Task<List<string>> CheckAndUnlockAchievementsAsync(int userId, TaskEntity completedTask)
        {
            var newlyUnlockedTitles = new List<string>();

            // Загружаем пользователя вместе с уже открытыми достижениями
            var user = await _context.Users.Include(u => u.Achievements).FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return newlyUnlockedTitles;

            // Считаем общее количество выполненных задач пользователя
            int totalCompleted = await _context.Tasks.CountAsync(t => t.UserId == userId && t.Status == TaskStatus.Completed);

            // Загружаем все возможные достижения из каталога
            var allAchievements = await _context.Achievements.ToListAsync();

            foreach (var achievement in allAchievements)
            {
                // Если ачивка уже есть у пользователя — пропускаем
                if (user.Achievements.Any(a => a.Id == achievement.Id)) continue;

                // Проверяем условия для открытия ачивки
                bool isConditionMet = achievement.Conditions switch
                {
                    "Complete_1" => totalCompleted >= 1,
                    "Complete_3" => totalCompleted >= 3,
                    "Category_1" => completedTask.CategoryId == 1,
                    "Period_Week" => completedTask.Period == Period.Week,
                    _ => false
                };

                // Если условие выполнено, добавляем достижение пользователю и сохраняем изменения
                if (isConditionMet)
                {
                    user.Achievements.Add(achievement);
                    newlyUnlockedTitles.Add($"{achievement.Icon} {achievement.Title}");
                }
            }

            if (newlyUnlockedTitles.Any())
            {
                await _context.SaveChangesAsync();
            }

            return newlyUnlockedTitles;
        }

        // Возвращает полный профиль пользователя со статистикой и всеми достижениями
        public async Task<UserProfileDto> GetUserProfileAsync(int userId)
        {
            var user = await _context.Users.Include(u => u.Achievements).AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId) ?? throw new InvalidOperationException("Пользователь не найден.");

            int completedCount = await _context.Tasks.CountAsync(t => t.UserId == userId && t.Status == TaskStatus.Completed);

            var allAchievements = await _context.Achievements.AsNoTracking().ToListAsync();

            var unlockedIds = user.Achievements.Select(a => a.Id).ToHashSet();

            return new UserProfileDto
            {
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                CompletedTasksCount = completedCount,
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