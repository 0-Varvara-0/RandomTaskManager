using RandomTaskManager.Mobile.Services;

namespace RandomTaskManager.Mobile.Views;

public partial class UserProfilePage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly int _userId;
    private string _username = "Пользователь";
    private string? _avatarUrl;

    public UserProfilePage(ApiService apiService, int userId)
    {
        InitializeComponent();
        _apiService = apiService;
        _userId = userId;
    }

    // Переопределяем метод OnAppearing для загрузки профиля пользователя при отображении страницы
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadProfileAsync();
    }

    // Метод для загрузки профиля пользователя по его идентификатору
    private async Task LoadProfileAsync()
    {
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        var profile = await _apiService.GetUserProfileByIdAsync(_userId);

        LoadingIndicator.IsVisible = false;
        LoadingIndicator.IsRunning = false;

        if (profile == null)
        {
            await DisplayAlertAsync("Ошибка", "Не удалось загрузить профиль пользователя.", "ОК");
            return;
        }

        _username = profile.Username;
        _avatarUrl = profile.AvatarUrl;

        Title = profile.Username;
        UsernameLabel.Text = profile.Username;
        CompletedCountLabel.Text = $"Выполнено задач: {profile.CompletedTasksCount}";
        PeriodStatsLabel.Text = $"День: {profile.DayCompletedCount} • Неделя: {profile.WeekCompletedCount} • Месяц: {profile.MonthCompletedCount}";
        TimeSpentLabel.Text = $"Потрачено времени: {profile.TotalMinutesSpent} мин.";
        FavoriteCategoryLabel.Text = $"Любимая категория: {profile.FavoriteCategory ?? "пока нет"}";

        if (!string.IsNullOrEmpty(profile.AvatarUrl))
        {
            var bytes = await _apiService.GetImageBytesAsync(profile.AvatarUrl);
            if (bytes != null && bytes.Length > 0)
            {
                AvatarImage.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            }
        }

        // Отображение достижений пользователя
        AchievementsContainer.Children.Clear();
        foreach (var ach in profile.Achievements)
        {
            var border = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                Stroke = ach.IsUnlocked ? Color.FromArgb("#512BD4") : Colors.LightGray,
                BackgroundColor = ach.IsUnlocked ? Color.FromArgb("#F5F0FF") : Color.FromArgb("#F7F7F7"),
                StrokeThickness = 1,
                Padding = 12,
                Opacity = ach.IsUnlocked ? 1.0 : 0.6
            };

            var stack = new VerticalStackLayout { Spacing = 2 };
            stack.Children.Add(new Label
            {
                Text = $"{(ach.IsUnlocked ? "✅" : "🔒")} {ach.Icon} {ach.Title}".Trim(),
                FontSize = 15,
                FontAttributes = FontAttributes.Bold
            });
            stack.Children.Add(new Label
            {
                Text = ach.Description,
                FontSize = 13,
                TextColor = Colors.Gray
            });

            border.Content = stack;
            AchievementsContainer.Children.Add(border);
        }
    }

    // Переход в чат с этим пользователем
    private async void OnMessageClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new ChatPage(_apiService, _userId, _username, _avatarUrl));
    }
}