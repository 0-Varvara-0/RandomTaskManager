using RandomTaskManager.Mobile.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace RandomTaskManager.Mobile.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;

        // Адрес твоего локального бэкенда
        private readonly string _baseUrl = DeviceInfo.Platform == DevicePlatform.Android ? "https://10.0.2.2:7288" : "https://localhost:7288";
        public string BaseUrl => _baseUrl; // Публичное свойство для доступа к базовому URL

        private string? _jwtToken;

        public ApiService()
        {
            // Игнорируем ошибку самоподписанного SSL-сертификата localhost
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            };

            _httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri(_baseUrl)
            };

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        // Проверка, есть ли сохранённый токен
        public async Task<bool> IsLoggedInAsync()
        {
            if (string.IsNullOrEmpty(_jwtToken))
            {
                _jwtToken = await SecureStorage.Default.GetAsync("jwt_token");
            }

            if (!string.IsNullOrEmpty(_jwtToken))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
                return true;
            }

            return false;
        }

        // Выход из аккаунта
        public void Logout()
        {
            _jwtToken = null;
            SecureStorage.Default.Remove("jwt_token");
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }

        // Сохранение токена после входа/регистрации
        private async Task SaveTokenAsync(string token)
        {
            _jwtToken = token;
            await SecureStorage.Default.SetAsync("jwt_token", token);
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
        }

        // Регистрация
        public async Task<(bool Success, string ErrorMessage)> RegisterAsync(string username, string email, string password)
        {
            try
            {
                var request = new RegisterRequest { Username = username, Email = email, Password = password };
                var response = await _httpClient.PostAsJsonAsync("/api/Auth/register", request); // автоматически превращает C#-объект в JSON и отправляет POST-запрос

                if (response.IsSuccessStatusCode)
                {
                    var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(_jsonOptions); // автоматически превращает JSON-ответ в C#-объект
                    if (auth != null && !string.IsNullOrEmpty(auth.Token))
                    {
                        await SaveTokenAsync(auth.Token);
                        return (true, string.Empty);
                    }
                }

                var error = await ReadErrorMessageAsync(response);
                return (false, error);
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка сети: {ex.Message}");
            }
        }

        // Вход в аккаунт
        public async Task<(bool Success, string ErrorMessage)> LoginAsync(string email, string password)
        {
            try
            {
                var request = new LoginRequest { Email = email, Password = password };
                var response = await _httpClient.PostAsJsonAsync("/api/Auth/login", request);

                if (response.IsSuccessStatusCode)
                {
                    var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(_jsonOptions);
                    if (auth != null && !string.IsNullOrEmpty(auth.Token))
                    {
                        await SaveTokenAsync(auth.Token);
                        return (true, string.Empty);
                    }
                }

                var error = await ReadErrorMessageAsync(response);
                return (false, error);
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка сети: {ex.Message}");
            }
        }

        // Генерация задачи с помощью AI

        public async Task<(TaskResponse? Task, string ErrorMessage)> GenerateAiTaskAsync(int period, int? categoryId = null, int? tagId = null)
        {
            try
            {
                var request = new GenerateTaskRequest { Period = period, CategoryId = categoryId, TagId = tagId };
                var response = await _httpClient.PostAsJsonAsync("/api/Tasks/generate-ai", request);

                if (response.IsSuccessStatusCode)
                {
                    var task = await response.Content.ReadFromJsonAsync<TaskResponse>(_jsonOptions);
                    return (task, string.Empty);
                }

                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
        }

        // Принятие задачи
        public async Task<(bool Success, string ErrorMessage)> AcceptTaskAsync(int taskId)
        {
            try
            {
                var response = await _httpClient.PostAsync($"/api/Tasks/accept/{taskId}", null);
                if (response.IsSuccessStatusCode) return (true, string.Empty);
                return (false, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка сети: {ex.Message}");
            }
        }

        // Завершение задачи
        public async Task<(CompleteTaskResponse? Result, string ErrorMessage)> CompleteTaskAsync(int taskId)
        {
            try
            {
                var response = await _httpClient.PostAsync($"/api/Tasks/complete/{taskId}", null);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<CompleteTaskResponse>(_jsonOptions);
                    return (result, string.Empty);
                }
                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
        }

        // Получение списка активных задач
        public async Task<List<TaskResponse>> GetActiveTasksAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/Tasks/active");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<List<TaskResponse>>(_jsonOptions) ?? new();
                }
            }
            catch
            {
                // Возвращаем пустой список при ошибке
            }
            return new();
        }

        // Загрузка аватара профиля
        public async Task<(string? AvatarUrl, string ErrorMessage)> UploadAvatarAsync(Stream fileStream, string fileName)
        {
            try
            {
                // Создаём multipart/form-data контент для отправки файла
                using var content = new MultipartFormDataContent();
                var streamContent = new StreamContent(fileStream);
                content.Add(streamContent, "file", fileName);

                // Отправляем POST-запрос на загрузку аватара
                var response = await _httpClient.PostAsync("/api/Profile/avatar", content);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("avatarUrl", out var urlProp))
                    {
                        return (urlProp.GetString(), string.Empty);
                    }
                    return (null, "Сервер не вернул ссылку на аватар.");
                }

                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
        }

        // Получение профиля пользователя
        public async Task<ProfileResponse?> GetProfileAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/Profile");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<ProfileResponse>(_jsonOptions);
                }
            }
            catch
            {
                // Возвращаем null при ошибке
            }
            return null;
        }

        // Скачивание байтов аватара
        public async Task<byte[]?> GetAvatarBytesAsync(string avatarUrl)
        {
            try
            {
                return await _httpClient.GetByteArrayAsync(avatarUrl);
            }
            catch
            {
                return null;
            }
        }

        // Обновление имени пользователя
        public async Task<(bool Success, string ErrorMessage)> UpdateUsernameAsync(string newUsername)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync("/api/Profile/username", new { Username = newUsername });
                if (response.IsSuccessStatusCode)
                    return (true, string.Empty);

                return (false, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка сети: {ex.Message}");
            }
        }

        // Скачивание байтов любого изображения с сервера (аватары и фото постов)
        public async Task<byte[]?> GetImageBytesAsync(string imageUrl)
        {
            try
            {
                return await _httpClient.GetByteArrayAsync(imageUrl);
            }
            catch
            {
                return null;
            }
        }

        // Получение всех постов ленты
        public async Task<List<PostResponse>> GetFeedAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/Feed");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<List<PostResponse>>(_jsonOptions) ?? new();
                }
            }
            catch
            {
                // Возвращаем пустой список при ошибке сети
            }
            return new();
        }

        // Публикация нового поста (с описанием и/или фото)
        public async Task<(PostResponse? Post, string ErrorMessage)> CreatePostAsync(string description, byte[]? imageBytes, string? fileName)
        {
            try
            {
                // Создаём multipart/form-data контент для отправки описания и файла
                using var content = new MultipartFormDataContent();
                content.Add(new StringContent(description ?? string.Empty), "description");

                // Если есть фото, добавляем его в контент
                if (imageBytes != null && imageBytes.Length > 0 && !string.IsNullOrEmpty(fileName))
                {
                    var fileContent = new ByteArrayContent(imageBytes);
                    content.Add(fileContent, "file", fileName);
                }

                // Отправляем POST-запрос на создание поста
                var response = await _httpClient.PostAsync("/api/Feed", content);
                if (response.IsSuccessStatusCode)
                {
                    var post = await response.Content.ReadFromJsonAsync<PostResponse>(_jsonOptions);
                    return (post, string.Empty);
                }

                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
        }

        // Удаление поста
        public async Task<(bool Success, string ErrorMessage)> DeletePostAsync(int postId)
        {
            try
            {
                // Отправляем DELETE-запрос на удаление поста
                var response = await _httpClient.DeleteAsync($"/api/Feed/{postId}");
                if (response.IsSuccessStatusCode) return (true, string.Empty);
                return (false, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка сети: {ex.Message}");
            }
        }

        // Переключение лайка на посте
        public async Task<(LikeToggleResponse? Result, string ErrorMessage)> ToggleLikeAsync(int postId)
        {
            try
            {
                // Отправляем POST-запрос на переключение лайка
                var response = await _httpClient.PostAsync($"/api/Feed/{postId}/like", null);
                if (response.IsSuccessStatusCode)
                {
                    // Читаем ответ сервера, который содержит обновлённое количество лайков и статус лайка
                    var result = await response.Content.ReadFromJsonAsync<LikeToggleResponse>(_jsonOptions);
                    return (result, string.Empty);
                }
                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
        }

        // Добавление комментария к посту
        public async Task<(PostCommentResponse? Comment, string ErrorMessage)> AddCommentAsync(int postId, string text)
        {
            try
            {
                // Отправляем POST-запрос на добавление комментария к посту
                var response = await _httpClient.PostAsJsonAsync($"/api/Feed/{postId}/comments", new { Text = text });
                if (response.IsSuccessStatusCode)
                {
                    // Читаем ответ сервера, который содержит данные нового комментария
                    var comment = await response.Content.ReadFromJsonAsync<PostCommentResponse>(_jsonOptions);
                    return (comment, string.Empty);
                }
                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
        }

        // Удаление комментария
        public async Task<(bool Success, string ErrorMessage)> DeleteCommentAsync(int commentId)
        {
            try
            {
                // Отправляем DELETE-запрос на удаление комментария
                var response = await _httpClient.DeleteAsync($"/api/Feed/comments/{commentId}");
                if (response.IsSuccessStatusCode) return (true, string.Empty);
                return (false, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка сети: {ex.Message}");
            }
        }

        // Поиск пользователей по имени
        public async Task<List<UserSearchItem>> SearchUsersAsync(string query)
        {
            try
            {
                // Кодируем строку запроса, чтобы избежать проблем с символами в URL
                var encoded = Uri.EscapeDataString(query ?? string.Empty);
                var response = await _httpClient.GetAsync($"/api/Profile/search?query={encoded}");
                if (response.IsSuccessStatusCode)
                {
                    // Читаем ответ сервера, который содержит список пользователей, соответствующих поисковому запросу
                    return await response.Content.ReadFromJsonAsync<List<UserSearchItem>>(_jsonOptions) ?? new();
                }
            }
            catch
            {
                // Возвращаем пустой список при ошибке
            }
            return new();
        }

        // Получение публичного профиля пользователя по ID
        public async Task<PublicUserProfileResponse?> GetUserProfileByIdAsync(int userId)
        {
            try
            {
                // Получаем профиль пользователя по его идентификатору
                var response = await _httpClient.GetAsync($"/api/Profile/{userId}");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<PublicUserProfileResponse>(_jsonOptions);
                }
            }
            catch
            {
                // Возвращаем null при ошибке
            }
            return null;
        }

        // Получение списка диалогов текущего пользователя
        public async Task<(List<ChatPreviewResponse>? Chats, string ErrorMessage)> GetChatsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/Chat");
                if (response.IsSuccessStatusCode)
                {
                    // Читаем ответ сервера, который содержит список диалогов текущего пользователя
                    var chats = await response.Content.ReadFromJsonAsync<List<ChatPreviewResponse>>(_jsonOptions) ?? new();
                    return (chats, string.Empty);
                }

                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка загрузки чатов: {ex.Message}");
            }
        }

        // Получение истории сообщений с пользователем
        public async Task<List<ChatMessageResponse>> GetMessagesAsync(int otherUserId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/Chat/{otherUserId}");
                if (response.IsSuccessStatusCode)
                {
                    // Читаем ответ сервера, который содержит историю сообщений с указанным пользователем
                    return await response.Content.ReadFromJsonAsync<List<ChatMessageResponse>>(_jsonOptions) ?? new();
                }
            }
            catch
            {
                // Возвращаем пустой список при ошибке
            }
            return new();
        }

        // Отправка сообщения пользователю
        public async Task<(ChatMessageResponse? Message, string ErrorMessage)> SendMessageAsync(int otherUserId, string text)
        {
            try
            {
                // Отправляем POST-запрос на отправку сообщения указанному пользователю
                var response = await _httpClient.PostAsJsonAsync($"/api/Chat/{otherUserId}", new { Text = text });
                if (response.IsSuccessStatusCode)
                {
                    // Читаем ответ сервера, который содержит данные отправленного сообщения
                    var msg = await response.Content.ReadFromJsonAsync<ChatMessageResponse>(_jsonOptions);
                    return (msg, string.Empty);
                }
                return (null, await ReadErrorMessageAsync(response));
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
        }

        // Чтение сообщения об ошибке из ответа сервера
        private async Task<string> ReadErrorMessageAsync(HttpResponseMessage response)
        {
            try
            {
                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                {
                    return msg.GetString() ?? $"Ошибка ({(int)response.StatusCode})";
                }
                return json;
            }
            catch
            {
                return $"Ошибка сервера ({(int)response.StatusCode})";
            }
        }
    }
}