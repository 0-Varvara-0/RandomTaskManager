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
        CompletedCountLabel.Text = $"Выполнено задач: {profile.CompletedTasksCount}";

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

    // Обработчик нажатия кнопки выхода из аккаунта
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlertAsync("Выход", "Вы точно хотите выйти из аккаунта?", "Да", "Нет");
        if (!confirm) return;

        _apiService.Logout();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}