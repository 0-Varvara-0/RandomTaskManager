using RandomTaskManager.Models.Enums;
using TaskEntity = RandomTaskManager.Models.Entities.Task;

namespace RandomTaskManager.Services.Interfaces
{
    public interface ITaskService
    {
        // Закрепляет задачу за пользователем при нажатии кнопки «Принять»
        Task<bool> AcceptTaskAsync(int taskId, int userId);

        // Отмечает задачу как выполненную
        Task<(bool Success, List<string> UnlockedAchievements)> CompleteTaskAsync(int taskId, int userId);

        // Возвращает список всех активных задач пользователя (максимум 3 — по одной на каждый слот)
        Task<List<TaskEntity>> GetUserActiveTasksAsync(int userId);

        // Сброс базы данных
        Task ResetDatabaseStateAsync();

        // Генерация задачи через нейросеть
        Task<TaskEntity?> GenerateAiTaskAsync(int userId, Period period, int? categoryId = null, int? tagId = null);
    }
}