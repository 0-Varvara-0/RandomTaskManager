using RandomTaskManager.Mobile.Services;

namespace RandomTaskManager.Mobile.Views;

public partial class ProfilePage : ContentPage
{
    private readonly ApiService _apiService;

    public ProfilePage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    // Каждый раз, когда пользователь открывает эту вкладку — обновляем профиль
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadProfileAsync();
    }

    // Загрузка профиля пользователя и отображение его данных на странице
    private async Task LoadProfileAsync()
    {
        var profile = await _apiService.GetProfileAsync();
        if (profile == null)
        {
            UsernameLabel.Text = "Не удалось загрузить профиль";
            return;
        }

        UsernameLabel.Text = profile.Username;
        EmailLabel.Text = profile.Email;

        // Если у пользователя есть аватар, загружаем его
        if (!string.IsNullOrEmpty(profile.AvatarUrl))
        {
            await LoadAvatarImageAsync(profile.AvatarUrl);
        }

        // Отображение статистики пользователя
        CompletedCountLabel.Text = $"Выполнено задач: {profile.CompletedTasksCount}";
        PeriodsStatsLabel.Text = $"День: {profile.DayCompletedCount} • Неделя: {profile.WeekCompletedCount} • Месяц: {profile.MonthCompletedCount}";

        // Отображение общей статистики и любимой категории
        string favCat = string.IsNullOrEmpty(profile.FavoriteCategory) ? "пока нет" : profile.FavoriteCategory;
        TimeAndCategoryLabel.Text = $"Всего времени: ~{profile.TotalMinutesSpent} мин. • Любимая категория: {favCat}";

        // Отображение прогресса по достижениям
        int unlockedCount = profile.Achievements.Count(a => a.IsUnlocked);
        AchievementsProgressLabel.Text = $"Достижений открыто: {unlockedCount} из {profile.Achievements.Count}";

        AchievementsContainer.Children.Clear();

        // Создаем карточки для каждого достижения и добавляем их в контейнер
        foreach (var ach in profile.Achievements)
        {
            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                Stroke = ach.IsUnlocked ? Color.FromArgb("#2E7D32") : Colors.LightGray,
                BackgroundColor = ach.IsUnlocked ? Color.FromArgb("#E8F5E9") : Colors.Transparent,
                StrokeThickness = 1,
                Padding = 12
            };

            var stack = new VerticalStackLayout { Spacing = 4 };
            stack.Children.Add(new Label
            {
                Text = ach.IsUnlocked ? $"🏆 {ach.Title}" : $"🔒 {ach.Title}",
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = ach.IsUnlocked ? Colors.Black : Colors.Gray
            });
            stack.Children.Add(new Label
            {
                Text = ach.Description,
                FontSize = 13,
                TextColor = ach.IsUnlocked ? Colors.DimGray : Colors.Gray
            });

            card.Content = stack;
            AchievementsContainer.Children.Add(card);
        }
    }

    // Загрузка аватара пользователя по URL и отображение его на странице
    private async Task LoadAvatarImageAsync(string avatarUrl)
    {
        var bytes = await _apiService.GetAvatarBytesAsync(avatarUrl);
        if (bytes != null && bytes.Length > 0)
        {
            AvatarImage.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
        }
    }

    // Меню настроек профиля по нажатию на "⋮"
    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        string action = await DisplayActionSheetAsync("Настройки профиля", "Отмена", null, "Сменить фото", "Сменить имя");

        if (action == "Сменить фото")
        {
            await ChangeAvatarAsync();
        }
        else if (action == "Сменить имя")
        {
            await ChangeUsernameAsync();
        }
    }

    // Выбор фото из галереи и отправка на сервер
    private async Task ChangeAvatarAsync()
    {
        try
        {
            var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
            var photo = photos.FirstOrDefault();
            if (photo == null) return;

            // Проверяем расширение файла
            using var stream = await photo.OpenReadAsync();
            var (avatarUrl, error) = await _apiService.UploadAvatarAsync(stream, photo.FileName);

            if (string.IsNullOrEmpty(avatarUrl))
            {
                await DisplayAlertAsync("Ошибка", error, "ОК");
                return;
            }

            await LoadAvatarImageAsync(avatarUrl);
            await DisplayAlertAsync("Готово", "Аватар обновлён!", "ОК");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка", $"Не удалось загрузить фото: {ex.Message}", "ОК");
        }
    }

    // Смена имени пользователя
    private async Task ChangeUsernameAsync()
    {
        string? newName = await DisplayPromptAsync(
            "Сменить имя",
            "Введите новое имя пользователя:",
            "Сохранить",
            "Отмена",
            initialValue: UsernameLabel.Text);

        if (string.IsNullOrWhiteSpace(newName)) return;

        var (success, error) = await _apiService.UpdateUsernameAsync(newName);
        if (!success)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        UsernameLabel.Text = newName.Trim();
        await DisplayAlertAsync("Готово", "Имя обновлено!", "ОК");
    }

    // Обработчик нажатия кнопки выхода из аккаунта
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlertAsync("Выход", "Вы точно хотите выйти из аккаунта?", "Да", "Нет");
        if (!confirm) return;

        _apiService.Logout();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}