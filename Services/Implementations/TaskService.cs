using Microsoft.EntityFrameworkCore;
using RandomTaskManager.Data;
using RandomTaskManager.Models.Enums;
using RandomTaskManager.Services.Interfaces;

using TaskEntity = RandomTaskManager.Models.Entities.Task;
using TaskStatus = RandomTaskManager.Models.Enums.TaskStatus;

namespace RandomTaskManager.Services.Implementations
{
    public class TaskService : ITaskService
    {
        private readonly AppDbContext _context;
        private readonly ILimitService _limitService;
        private readonly IAchievementService _achievementService;
        private readonly IAiTaskGeneratorService _aiGenerator;

        // Внедряем контекст базы, сервисы лимитов, достижений и ИИ-генерации
        public TaskService(
            AppDbContext context,
            ILimitService limitService,
            IAchievementService achievementService,
            IAiTaskGeneratorService aiGenerator)
        {
            _context = context;
            _limitService = limitService;
            _achievementService = achievementService;
            _aiGenerator = aiGenerator;
        }

        // Принятие задачу
        public async Task<bool> AcceptTaskAsync(int taskId, int userId)
        {
            // Ищет задачу Pending у этого пользователя
            var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.UserId == userId && t.Status == TaskStatus.Pending);

            if (task == null) // Задача не найдена
            {
                return false;
            }

            var existingActiveTask = await _context.Tasks.FirstOrDefaultAsync(t => t.UserId == userId && t.Period == task.Period && t.Status == TaskStatus.Active);

            if (existingActiveTask != null) // если уже есть активная задача в этом периоде
            {
                existingActiveTask.UserId = null;
                existingActiveTask.Status = TaskStatus.Available;
            }

            // Переводим новую задачу в статус Active и привязываем к пользователю
            task.Status = TaskStatus.Active;
            task.CreatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        // Выполнение задачи
        public async Task<(bool Success, List<string> UnlockedAchievements)> CompleteTaskAsync(int taskId, int userId)
        {
            var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.UserId == userId && t.Status == TaskStatus.Active);

            if (task == null)
            {
                return (false, new List<string>());
            }

            task.Status = TaskStatus.Completed;
            await _context.SaveChangesAsync();

            // Проверяем и выдаём новые достижения
            var unlockedAchievements = await _achievementService.CheckAndUnlockAchievementsAsync(userId, task);

            return (true, unlockedAchievements);
        }

        // Получение активных задач
        public async Task<List<TaskEntity>> GetUserActiveTasksAsync(int userId)
        {
            return await _context.Tasks
                .Include(t => t.Category)
                .Include(t => t.Tags)
                .Where(t => t.UserId == userId && t.Status == TaskStatus.Active)
                .AsNoTracking() // для оптимизации запроса на чтение
                .ToListAsync();
        }

        // Сброс базы данных
        public async Task ResetDatabaseStateAsync()
        {
            // Возвращаем все задачи в исходный доступный статус
            var tasks = await _context.Tasks.ToListAsync();
            foreach (var task in tasks)
            {
                task.Status = TaskStatus.Available;
                task.UserId = null;
            }

            // Очищаем историю суточных лимитов пользователей
            _context.UserLimits.RemoveRange(_context.UserLimits);

            await _context.SaveChangesAsync();
        }

        // Генерация уникальной задачи через нейросеть Gemini
        public async Task<TaskEntity?> GenerateAiTaskAsync(int userId, Period period, int? categoryId = null, int? tagId = null)
        {
            // Проверяем суточный лимит (3 попытки)
            if (!await _limitService.CanGenerateTaskAsync(userId, period))
            {
                throw new InvalidOperationException($"Вы исчерпали 3 попытки генерации задач на ({period}).");
            }

            // Если у пользователя уже висела предпросмотренная задача Pending — возвращаем её в каталог
            var previousPendingTask = await _context.Tasks.FirstOrDefaultAsync(t => t.UserId == userId && t.Period == period && t.Status == TaskStatus.Pending);

            if (previousPendingTask != null)
            {
                previousPendingTask.UserId = null;
                previousPendingTask.Status = TaskStatus.Available;
                await _context.SaveChangesAsync();
            }

            // Определяем категорию
            string? categoryName = null;
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                var category = await _context.Categories.FindAsync(categoryId.Value);
                categoryName = category?.Name;
            }

            // Если категория не указана и не найдена — выбираем случайную из базы
            if (categoryName == null)
            {
                var allCategories = await _context.Categories.AsNoTracking().ToListAsync();
                if (allCategories.Count == 0)
                    throw new InvalidOperationException("В базе данных нет ни одной категории. Проверьте DbInitializer.");

                var randomCategory = allCategories[Random.Shared.Next(allCategories.Count)];
                categoryId = randomCategory.Id;
                categoryName = randomCategory.Name;
            }

            // Ищем выбранный тег
            Models.Entities.Tag? selectedTag = null;
            if (tagId.HasValue && tagId.Value > 0)
            {
                selectedTag = await _context.Tags.FindAsync(tagId.Value);
            }

            // Запрашиваем новую задачу у Gemini API, передавая категорию и название тега
            var aiTask = await _aiGenerator.GenerateTaskAsync(period, categoryId, categoryName, selectedTag?.Name);
            if (aiTask == null) return null;

            // Если тег был выбран — привязываем его к задаче
            if (selectedTag != null)
            {
                aiTask.Tags.Add(selectedTag);
            }

            // Переводим задачу в статус Pending и привязываем к пользователю
            aiTask.UserId = userId;
            aiTask.Status = TaskStatus.Pending;

            // Увеличиваем количество использованных попыток генерации задач для пользователя
            await _limitService.IncrementUsageAsync(userId, period);

            // Сохраняем новую задачу в PostgreSQL и списываем 1 попытку лимита
            _context.Tasks.Add(aiTask);
            await _context.SaveChangesAsync();

            // Подгружаем навигационные свойства, чтобы категория и тег вернулись в DTO
            await _context.Entry(aiTask).Reference(t => t.Category).LoadAsync();

            return aiTask;
        }
    }
}