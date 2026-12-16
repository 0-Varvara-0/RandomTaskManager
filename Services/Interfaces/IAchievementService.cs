using RandomTaskManager.DTOs;
using TaskEntity = RandomTaskManager.Models.Entities.Task;

namespace RandomTaskManager.Services.Interfaces
{
    public interface IAchievementService
    {
        // Проверяет условия и разблокирует новые достижения после выполнения задачи
        Task<List<string>> CheckAndUnlockAchievementsAsync(int userId, TaskEntity completedTask);

        // Возвращает полный профиль пользователя со статистикой и всеми достижениями
        Task<UserProfileDto> GetUserProfileAsync(int userId);
    }
}