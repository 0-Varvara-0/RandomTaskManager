using RandomTaskManager.Models.Enums;
using RandomTaskManager.Services.Interfaces;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskEntity = RandomTaskManager.Models.Entities.Task;
using TaskStatus = RandomTaskManager.Models.Enums.TaskStatus;

namespace RandomTaskManager.Services.Implementations
{
    public class AiTaskGeneratorService : IAiTaskGeneratorService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public AiTaskGeneratorService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        // Генерация задачи с использованием нейросети Gemini
        public async Task<TaskEntity?> GenerateTaskAsync(Period period, int? categoryId, string? categoryName, string? tagName = null)
        {
            // Проверка наличия API-ключа Gemini в конфигурации
            var apiKey = _configuration["Gemini:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("Не настроен Gemini:ApiKey в appsettings.json.");
            }

            // Формирование текста запроса для нейросети на основе периода и категории
            string periodText = period switch
            {
                Period.Day => "на 1 день (простая, выполнимая за 10-40 минут)",
                Period.Week => "на 1 неделю (средней сложности)",
                Period.Month => "на 1 месяц (крупная цель или челлендж)",
                _ => "на 1 день"
            };

            string categoryText = string.IsNullOrEmpty(categoryName) ? "любой полезной категории (спорт, обучение, быт)" : $"категории «{categoryName}»";

            // Если пользователь выбрал конкретный тег — добавляем его в промпт как дополнительное пожелание
            string tagText = string.IsNullOrEmpty(tagName) ? "" : $" с учётом тега «{tagName}»";

            string prompt = $"Придумай одну конкретную, выполнимую и интересную задачу для мобильного трекера привычек {periodText} из {categoryText}{tagText}. " +
                            "Ответь СТРОГО в формате JSON без markdown-обёрток со следующими полями: " +
                            "{\"title\": \"короткое название до 50 символов\", \"description\": \"понятное описание 1-2 предложения\", \"durationMinutes\": число_минут, \"difficulty\": число_от_1_до_3}."; ;

            // Формирование тела запроса к API Gemini
            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[] { new { text = prompt } }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json"
                }
            };

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent?key={apiKey}";
            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            // Отправка POST-запроса к API Gemini с автоповтором при 503
            HttpResponseMessage? response = null;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                response = await _httpClient.PostAsync(url, content);
                if (response.StatusCode != System.Net.HttpStatusCode.ServiceUnavailable) break;

                await Task.Delay(1500); // ждём 1.5 секунды и пробуем снова
            }

            // Проверка успешности ответа от API Gemini
            if (response == null || !response.IsSuccessStatusCode)
            {
                var errorText = response != null ? await response.Content.ReadAsStringAsync() : "Нет ответа";
                throw new InvalidOperationException($"Ошибка Gemini API ({response?.StatusCode}): {errorText}");
            }

            // Чтение и десериализация ответа от API Gemini
            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);

            var rawText = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrWhiteSpace(rawText)) return null;

            // превращает JSON-строку от нейросети в обычный C#-объект со свойствами Title, Description, DurationMinutes и Difficulty
            var aiTask = JsonSerializer.Deserialize<AiGeneratedTaskPayload>(rawText, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (aiTask == null) return null;

            // Проверка корректности данных, полученных от нейросети
            int validCategoryId = (categoryId.HasValue && categoryId.Value > 0) ? categoryId.Value : 1;
            Difficulty difficulty = aiTask.Difficulty switch
            {
                1 => Difficulty.Easy,
                2 => Difficulty.Medium,
                3 => Difficulty.Hard,
                _ => Difficulty.Easy
            };

            // Создание и возврат новой задачи на основе данных от нейросети
            return new TaskEntity
            {
                Title = aiTask.Title,
                Description = aiTask.Description,
                DurationMinutes = aiTask.DurationMinutes > 0 ? aiTask.DurationMinutes : 15,
                Difficulty = difficulty,
                Period = period,
                Status = TaskStatus.Available,
                CategoryId = validCategoryId,
                CreatedAt = DateTime.UtcNow
            };
        }

        // для десериализации ответа от нейросети
        private class AiGeneratedTaskPayload
        {
            [JsonPropertyName("title")]
            public string Title { get; set; } = string.Empty;

            [JsonPropertyName("description")]
            public string Description { get; set; } = string.Empty;

            [JsonPropertyName("durationMinutes")]
            public int DurationMinutes { get; set; }

            [JsonPropertyName("difficulty")]
            public int Difficulty { get; set; }
        }
    }
}