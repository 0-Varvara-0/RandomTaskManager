using RandomTaskManager.Models.Enums;
using TaskEntity = RandomTaskManager.Models.Entities.Task;

namespace RandomTaskManager.Services.Interfaces
{
    public interface IAiTaskGeneratorService
    {
        // Генерирует новую задачу через нейросеть для указанного периода и категории
        Task<TaskEntity?> GenerateTaskAsync(Period period, int? categoryId, string? categoryName, string? tagName = null);
    }
}