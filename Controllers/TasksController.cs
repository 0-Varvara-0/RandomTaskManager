using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RandomTaskManager.Data;
using RandomTaskManager.DTOs.Tasks;
using RandomTaskManager.Services.Interfaces;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace RandomTaskManager.Controllers
{
    [Authorize] // Все эндпоинты контроллера требуют валидный JWT-токен
    [ApiController]
    [Route("api/[controller]")]
    public class TasksController : ControllerBase
    {
        private readonly ITaskService _taskService;
        private readonly IWebHostEnvironment _env;

        public TasksController(ITaskService taskService, IWebHostEnvironment env)
        {
            _taskService = taskService;
            _env = env;
        }

        // метод для извлечения UserId из JWT-токена
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                throw new UnauthorizedAccessException("Не удалось определить пользователя из токена.");
            }
            return userId;
        }

        /// <summary>
        /// Получение списка всех тегов для выпадающего списка в мобильном приложении
        /// </summary>
        [HttpGet("tags")]
        public async Task<IActionResult> GetTags([FromServices] AppDbContext db)
        {
            var tags = await db.Tags
                .AsNoTracking()
                .Select(t => new { t.Id, t.Name })
                .ToListAsync();

            return Ok(tags);
        }

        /// <summary>
        /// Сгенерировать уникальную задачу через нейросеть (Gemini API)
        /// </summary>
        [HttpPost("generate-ai")]
        public async Task<IActionResult> GenerateAiTask([FromBody] GenerateTaskRequestDto request)
        {
            try
            {
                int userId = GetCurrentUserId();
                var task = await _taskService.GenerateAiTaskAsync(userId, request.Period, request.CategoryId, request.TagId);

                if (task == null)
                {
                    return BadRequest(new { message = "Не удалось сгенерировать задачу через ИИ." });
                }

                var response = new TaskResponseDto
                {
                    Id = task.Id,
                    Title = task.Title,
                    Description = task.Description,
                    Period = task.Period.ToString(),
                    Status = task.Status.ToString(),
                    DurationMinutes = task.DurationMinutes,
                    CategoryName = task.Category?.Name,
                    Tags = task.Tags.Select(tag => tag.Name).ToList()
                };

                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Подтвердить и принять предпросмотренную задачу в свой активный слот
        /// </summary>
        [HttpPost("accept/{taskId}")]
        public async Task<IActionResult> AcceptTask(int taskId)
        {
            int userId = GetCurrentUserId();
            var success = await _taskService.AcceptTaskAsync(taskId, userId);

            if (!success)
            {
                return BadRequest(new { message = "Не удалось принять задачу. Убедитесь, что она находится у вас на предпросмотре." });
            }

            return Ok(new { message = "Задача успешно принята к выполнению!" });
        }

        /// <summary>
        /// Отметить активную задачу как выполненную
        /// </summary>
        [HttpPost("complete/{taskId}")]
        public async Task<IActionResult> CompleteTask(int taskId)
        {
            int userId = GetCurrentUserId();
            var (success, unlockedAchievements) = await _taskService.CompleteTaskAsync(taskId, userId);

            if (!success)
            {
                return BadRequest(new { message = "Не удалось завершить задачу. Задача не найдена." });
            }

            return Ok(new
            {
                message = "Поздравляем! Задача выполнена.",
                newAchievements = unlockedAchievements
            });
        }

        /// <summary>
        /// Получить текущие активные задачи пользователя (до 3 штук: Day, Week, Month)
        /// </summary>
        [HttpGet("active")]
        public async Task<IActionResult> GetActiveTasks()
        {
            int userId = GetCurrentUserId();
            var tasks = await _taskService.GetUserActiveTasksAsync(userId);

            var response = tasks.Select(t => new TaskResponseDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Period = t.Period.ToString(),
                Status = t.Status.ToString(),
                DurationMinutes = t.DurationMinutes,
                CategoryName = t.Category?.Name,
                Tags = t.Tags.Select(tag => tag.Name).ToList()
            });

            return Ok(response);
        }

        /// <summary>
        /// [DEV ONLY] Сброс состояния всех задач и лимитов
        /// </summary>
        [AllowAnonymous] // Можно вызывать сброс в режиме разработки без токена
        [HttpPost("reset")]
        public async Task<IActionResult> ResetData()
        {
            if (!_env.IsDevelopment())
            {
                return Forbid("Данный метод доступен только в режиме разработки.");
            }

            await _taskService.ResetDatabaseStateAsync();
            return Ok(new { message = "Состояние базы данных и лимиты успешно сброшены!" });
        }
    }
}