using RandomTaskManager.Mobile.Models;
using RandomTaskManager.Mobile.Services;

namespace RandomTaskManager.Mobile.Views;

public partial class TasksPage : ContentPage
{
    private readonly ApiService _apiService;
    private TaskResponse? _pendingTask;

    public TasksPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    // Каждый раз, когда пользователь открывает эту вкладку — обновляем список активных задач
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadActiveTasksAsync();
    }

    // Генерация задачи через Gemini AI
    private async void OnGenerateClicked(object sender, EventArgs e)
    {
        // Проверяем, выбран ли период
        SetLoading(true);
        int period = PeriodPicker.SelectedIndex >= 0 ? PeriodPicker.SelectedIndex : 0;

        // Индекс 0 = "Любая" (передаём null), индексы 1..8 совпадают с Id категорий в БД
        int? categoryId = CategoryPicker.SelectedIndex > 0 ? CategoryPicker.SelectedIndex : null;

        // Индекс 0 = "Без тега" (передаём null), индексы 1..6 совпадают с Id тегов в БД
        int? tagId = TagPicker.SelectedIndex > 0 ? TagPicker.SelectedIndex : null;

        // Вызываем API для генерации задачи с учётом периода, категории и тега
        var (task, error) = await _apiService.GenerateAiTaskAsync(period, categoryId, tagId);
        SetLoading(false);

        if (task == null)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        _pendingTask = task;
        PendingTitleLabel.Text = task.Title;
        PendingDescriptionLabel.Text = task.Description;

        // Формируем строку с информацией о периоде, длительности, категории и тегах
        string categoryInfo = !string.IsNullOrEmpty(task.CategoryName) ? $" • {task.CategoryName}" : "";
        string tagsInfo = task.Tags.Count > 0 ? $" • {string.Join(", ", task.Tags)}" : "";
        PendingMetaLabel.Text = $"Период: {task.Period} • ~{task.DurationMinutes} мин.{categoryInfo}{tagsInfo}";
        
        PendingTaskCard.IsVisible = true;
    }

    // Принятие предложенной задачи (Pending -> Active)
    private async void OnAcceptPendingClicked(object sender, EventArgs e)
    {
        if (_pendingTask == null) return;

        SetLoading(true);
        var (success, error) = await _apiService.AcceptTaskAsync(_pendingTask.Id);
        SetLoading(false);

        if (!success)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        _pendingTask = null;
        PendingTaskCard.IsVisible = false;
        await LoadActiveTasksAsync();
    }

    // Загрузка и отрисовка активных задач
    private async Task LoadActiveTasksAsync()
    {
        var tasks = await _apiService.GetActiveTasksAsync();
        ActiveTasksContainer.Children.Clear();

        EmptyActiveLabel.IsVisible = tasks.Count == 0;

        // Отрисовка каждой активной задачи в виде карточки
        foreach (var task in tasks)
        {
            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Stroke = Colors.LightGray,
                StrokeThickness = 1,
                Padding = 14
            };

            var stack = new VerticalStackLayout { Spacing = 6 };
            stack.Children.Add(new Label
            {
                Text = task.Title,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold
            });
            stack.Children.Add(new Label
            {
                Text = task.Description,
                FontSize = 14,
                TextColor = Colors.DimGray
            });

            // Формируем строку с информацией о периоде, длительности, категории и тегах
            string categoryInfo = !string.IsNullOrEmpty(task.CategoryName) ? $" • {task.CategoryName}" : "";
            string tagsInfo = task.Tags.Count > 0 ? $" • {string.Join(", ", task.Tags)}" : "";

            stack.Children.Add(new Label
            {
                Text = $"{task.Period} • ~{task.DurationMinutes} мин.{categoryInfo}{tagsInfo}",
                FontSize = 12,
                TextColor = Colors.Gray
            });

            var completeBtn = new Button
            {
                Text = "Выполнить",
                BackgroundColor = Color.FromArgb("#512BD4"),
                TextColor = Colors.White,
                Margin = new Thickness(0, 6, 0, 0)
            };

            completeBtn.Clicked += async (s, e) => await OnCompleteTaskClicked(task.Id);
            stack.Children.Add(completeBtn);

            card.Content = stack;
            ActiveTasksContainer.Children.Add(card);
        }
    }

    // Выполнение задачи (Active -> Completed) и показ полученных ачивок
    private async Task OnCompleteTaskClicked(int taskId)
    {
        var (result, error) = await _apiService.CompleteTaskAsync(taskId);
        if (result == null)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        if (result.UnlockedAchievements.Count > 0)
        {
            string achievementsText = string.Join("\n• ", result.UnlockedAchievements);
            await DisplayAlertAsync("Задача выполнена!", $"Новые достижения:\n• {achievementsText}", "Ура!");
        }
        else
        {
            await DisplayAlertAsync("Отлично!", "Задача отмечена как выполненная.", "ОК");
        }

        await LoadActiveTasksAsync();
    }

    // Показ или скрытие индикатора загрузки и блокировка кнопки генерации задачи
    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
        GenerateButton.IsEnabled = !isLoading;
    }
}