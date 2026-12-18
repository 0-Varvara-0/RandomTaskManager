using RandomTaskManager.Mobile.Models;
using RandomTaskManager.Mobile.Services;

namespace RandomTaskManager.Mobile.Views;

public partial class ChatPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly int _otherUserId;
    private readonly string _otherUsername;
    private IDispatcherTimer? _refreshTimer;
    private bool _isLoading;
    private int _lastRenderedCount = -1;
    private int _lastRenderedMessageId = -1;

    public ChatPage(ApiService apiService, int otherUserId, string otherUsername, string? otherAvatarUrl = null)
    {
        InitializeComponent();
        _apiService = apiService;
        _otherUserId = otherUserId;
        _otherUsername = otherUsername;
        Title = otherUsername;
    }

    // При открытии экрана загружаем сообщения и запускаем автообновление каждые 3 секунды
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadMessagesAsync(forceScroll: true); // Загружаем сообщения при открытии страницы

        // Создаем таймер для автообновления сообщений каждые 3 секунды
        _refreshTimer = Dispatcher.CreateTimer();
        _refreshTimer.Interval = TimeSpan.FromSeconds(3);
        _refreshTimer.Tick += async (s, e) => await LoadMessagesAsync(forceScroll: false);
        _refreshTimer.Start();
    }

    // Обязательно останавливаем таймер при уходе со страницы
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_refreshTimer != null)
        {
            _refreshTimer.Stop();
            _refreshTimer = null;
        }
    }

    // Метод для загрузки сообщений с указанным пользователем
    private async void OnOpenProfileClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new UserProfilePage(_apiService, _otherUserId));
    }

    // Метод для отправки сообщения
    private async void OnSendClicked(object? sender, EventArgs e)
    {
        string text = MessageEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text)) return;

        SendButton.IsEnabled = false;
        var (sentMsg, error) = await _apiService.SendMessageAsync(_otherUserId, text);
        SendButton.IsEnabled = true;

        if (sentMsg == null)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        MessageEntry.Text = string.Empty;
        await LoadMessagesAsync(forceScroll: true);
    }

    // Метод для загрузки сообщений с указанным пользователем
    private async Task LoadMessagesAsync(bool forceScroll)
    {
        if (_isLoading) return;
        _isLoading = true;

        try
        {
            // Получаем список сообщений с указанным пользователем
            var messages = await _apiService.GetMessagesAsync(_otherUserId);
            int latestId = messages.Count > 0 ? messages[^1].Id : 0;

            // Не перерисовываем экран, если новых сообщений нет
            if (!forceScroll && messages.Count == _lastRenderedCount && latestId == _lastRenderedMessageId)
                return;

            _lastRenderedCount = messages.Count;
            _lastRenderedMessageId = latestId;

            MessagesContainer.Children.Clear();

            // Если сообщений нет, показываем подсказку для начала диалога
            if (messages.Count == 0)
            {
                MessagesContainer.Children.Add(new Label
                {
                    Text = "Начните диалог — отправьте первое сообщение!",
                    FontSize = 14,
                    TextColor = Colors.Gray,
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, 30, 0, 0)
                });
                return;
            }

            // Строим визуальные элементы для каждого сообщения и добавляем их в контейнер
            View? lastBubble = null;
            foreach (var msg in messages)
            {
                lastBubble = BuildMessageBubble(msg);
                MessagesContainer.Children.Add(lastBubble);
            }

            // Прокручиваем чат к последнему сообщению
            if (lastBubble != null)
            {
                await Task.Delay(50); // Небольшая задержка, чтобы элементы успели отрисоваться перед прокруткой
                await MessagesScrollView.ScrollToAsync(lastBubble, ScrollToPosition.End, false);
            }
        }
        finally
        {
            _isLoading = false;
        }
    }

    // Метод для построения визуального элемента сообщения (пузырька)
    private View BuildMessageBubble(ChatMessageResponse msg)
    {
        var bubble = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            StrokeThickness = 0,
            Padding = new Thickness(12, 8),
            MaximumWidthRequest = 290,
            BackgroundColor = msg.IsMine ? Color.FromArgb("#512BD4") : Color.FromArgb("#EFEFEF"),
            HorizontalOptions = msg.IsMine ? LayoutOptions.End : LayoutOptions.Start
        };

        // Создаем вертикальный стек для текста сообщения и времени отправки
        var stack = new VerticalStackLayout { Spacing = 3 };
        stack.Children.Add(new Label
        {
            Text = msg.Text,
            FontSize = 14,
            TextColor = msg.IsMine ? Colors.White : Colors.Black
        });

        // Формируем текст времени отправки сообщения и добавляем галочки прочтения для своих сообщений
        string timeText = msg.SentAt.ToLocalTime().ToString("HH:mm");
        if (msg.IsMine)
        {
            timeText += msg.IsRead ? " ✓✓" : " ✓";
        }

        // Добавляем метку времени в пузырек сообщения
        stack.Children.Add(new Label
        {
            Text = timeText,
            FontSize = 10,
            TextColor = msg.IsMine ? Color.FromArgb("#D7CEFF") : Colors.Gray,
            HorizontalOptions = LayoutOptions.End
        });

        bubble.Content = stack;
        return bubble;
    }
}