using RandomTaskManager.Mobile.Models;
using RandomTaskManager.Mobile.Services;

namespace RandomTaskManager.Mobile.Views;

public partial class ChatsPage : ContentPage
{
    private readonly ApiService _apiService;
    private CancellationTokenSource? _searchCts;
    private IDispatcherTimer? _refreshTimer;
    private bool _isLoadingChats;
    private string _lastChatsSignature = string.Empty; // Подпись последнего загруженного списка диалогов для проверки изменений

    public ChatsPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    // При открытии страницы загружаем список диалогов и запускаем автообновление каждые 3 секунды
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Сбрасываем кэш, чтобы список гарантированно обновился при открытии/возврате на вкладку
        _lastChatsSignature = string.Empty;
        await LoadChatsAsync(forceRebuild: true);

        // Останавливаем старый таймер перед запуском нового, чтобы не плодить дубли
        _refreshTimer?.Stop();
        _refreshTimer = Dispatcher.CreateTimer();
        _refreshTimer.Interval = TimeSpan.FromSeconds(3);
        _refreshTimer.Tick += async (s, e) => await LoadChatsAsync(forceRebuild: false);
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

    // Метод для обработки нажатия кнопки "Обновить"
    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadChatsAsync(forceRebuild: true); // Загружаем список диалогов с принудительным обновлением
        if (!string.IsNullOrWhiteSpace(UserSearchBar.Text))
        {
            await RunSearchAsync(UserSearchBar.Text);
        }
    }

    // Поиск при вводе текста (с небольшой задержкой 350 мс, чтобы не перегружать сервер)
    private async void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchCts?.Cancel();
        string query = e.NewTextValue?.Trim() ?? string.Empty;

        // Если строка поиска пустая, скрываем результаты и очищаем контейнер
        if (string.IsNullOrWhiteSpace(query))
        {
            SearchResultsSection.IsVisible = false;
            SearchResultsContainer.Children.Clear();
            return;
        }

        // Создаем новый токен для текущего запроса поиска
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        try
        {
            // Ждем 350 мс перед выполнением поиска, чтобы пользователь успел закончить ввод
            await Task.Delay(350, token);
            await RunSearchAsync(query);
        }
        catch (TaskCanceledException)
        {
            // Пользователь продолжает печатать — предыдущий запрос отменён
        }
    }

    // Метод для обработки нажатия кнопки поиска
    private async void OnSearchButtonPressed(object sender, EventArgs e)
    {
        string query = UserSearchBar.Text?.Trim() ?? string.Empty;
        await RunSearchAsync(query);
    }

    // Метод для выполнения поиска пользователей по имени
    private async Task RunSearchAsync(string query)
    {
        var users = await _apiService.SearchUsersAsync(query);
        SearchResultsSection.IsVisible = true;
        SearchResultsContainer.Children.Clear();
        EmptySearchLabel.IsVisible = users.Count == 0;

        // Строим карточки для каждого найденного пользователя и добавляем их в контейнер
        foreach (var user in users)
        {
            SearchResultsContainer.Children.Add(BuildSearchUserCard(user));
        }
    }

    // Метод для построения карточки найденного пользователя с аватаркой, именем и кнопкой "Написать"
    private Border BuildSearchUserCard(UserSearchItem user)
    {
        var card = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
            Stroke = Colors.LightGray,
            StrokeThickness = 1,
            Padding = 10
        };

        // Создаем сетку для размещения аватарки, информации о пользователе и кнопки "Написать"
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 10
        };

        var avatarImage = new Image
        {
            Aspect = Aspect.AspectFill,
            BackgroundColor = Color.FromArgb("#E8E8E8")
        };
        var avatarBorder = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
            Stroke = Color.FromArgb("#512BD4"),
            StrokeThickness = 1,
            WidthRequest = 40,
            HeightRequest = 40,
            Content = avatarImage
        };

        if (!string.IsNullOrEmpty(user.AvatarUrl))
        {
            _ = LoadImageAsync(avatarImage, user.AvatarUrl);
        }

        // Создаем вертикальный стек для отображения имени пользователя и количества выполненных задач
        var infoStack = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 2 };
        infoStack.Children.Add(new Label
        {
            Text = user.Username,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold
        });
        infoStack.Children.Add(new Label
        {
            Text = $"Выполнено задач: {user.CompletedTasksCount}",
            FontSize = 12,
            TextColor = Colors.Gray
        });

        // Нажатие на аватар или имя открывает профиль пользователя
        var openProfileTap = new TapGestureRecognizer();

        // Переход в профиль пользователя по тапу на аватар или имя
        openProfileTap.Tapped += async (s, e) => await Navigation.PushAsync(new UserProfilePage(_apiService, user.Id));
        avatarBorder.GestureRecognizers.Add(openProfileTap);
        infoStack.GestureRecognizers.Add(openProfileTap);

        var chatBtn = new Button
        {
            Text = "Написать",
            FontSize = 12,
            BackgroundColor = Color.FromArgb("#EFE9FF"),
            TextColor = Color.FromArgb("#512BD4"),
            FontAttributes = FontAttributes.Bold,
            Padding = new Thickness(10, 4),
            HeightRequest = 34,
            VerticalOptions = LayoutOptions.Center
        };
        chatBtn.Clicked += async (s, e) => await Navigation.PushAsync(new ChatPage(_apiService, user.Id, user.Username, user.AvatarUrl));

        grid.Add(avatarBorder, 0, 0);
        grid.Add(infoStack, 1, 0);
        grid.Add(chatBtn, 2, 0);

        card.Content = grid;
        return card;
    }

    // Метод для загрузки списка диалогов с сервера и обновления UI
    private async Task LoadChatsAsync(bool forceRebuild = false)
    {
        if (_isLoadingChats) return;
        _isLoadingChats = true;

        try
        {
            // Получаем список диалогов с сервера
            var (chats, error) = await _apiService.GetChatsAsync();

            if (chats == null)
            {
                EmptyChatsLabel.Text = $"Не удалось загрузить диалоги: {error}";
                EmptyChatsLabel.IsVisible = true;
                return;
            }

            // Строим подпись списка, чтобы не перерисовывать карточки, если ничего не поменялось
            string signature = string.Join("|", chats.Select(c => $"{c.OtherUserId}:{c.LastMessageAt.Ticks}:{c.LastMessageText}:{c.UnreadCount}")); // Формируем строку, которая будет уникально представлять текущее состояние списка диалогов

            if (!forceRebuild && signature == _lastChatsSignature) // Если подпись не изменилась и не требуется принудительная перерисовка, выходим из метода
                return;

            _lastChatsSignature = signature;

            ChatsContainer.Children.Clear();
            EmptyChatsLabel.Text = "У вас пока нет диалогов. Найдите пользователя выше и напишите ему!";
            EmptyChatsLabel.IsVisible = chats.Count == 0;

            // Строим карточки для каждого диалога и добавляем их в контейнер
            foreach (var chat in chats)
            {
                ChatsContainer.Children.Add(BuildChatPreviewCard(chat));
            }
        }
        finally
        {
            _isLoadingChats = false;
        }
    }

    // Метод для построения карточки диалога с аватаркой, именем, последним сообщением и количеством непрочитанных сообщений
    private Border BuildChatPreviewCard(ChatPreviewResponse chat)
    {
        var card = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Stroke = chat.UnreadCount > 0 ? Color.FromArgb("#512BD4") : Colors.LightGray,
            StrokeThickness = 1,
            Padding = 12
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 12
        };

        var avatarImage = new Image
        {
            Aspect = Aspect.AspectFill,
            BackgroundColor = Color.FromArgb("#E8E8E8")
        };
        var avatarBorder = new Border
        {
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 24 },
            Stroke = Color.FromArgb("#512BD4"),
            StrokeThickness = 1,
            WidthRequest = 48,
            HeightRequest = 48,
            Content = avatarImage
        };

        if (!string.IsNullOrEmpty(chat.OtherAvatarUrl))
        {
            _ = LoadImageAsync(avatarImage, chat.OtherAvatarUrl);
        }

        var centerStack = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 3 };
        centerStack.Children.Add(new Label
        {
            Text = chat.OtherUsername,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold
        });
        centerStack.Children.Add(new Label
        {
            Text = chat.LastMessageText,
            FontSize = 13,
            TextColor = Colors.Gray,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation
        });

        var rightStack = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.End,
            Spacing = 4
        };
        rightStack.Children.Add(new Label
        {
            Text = chat.LastMessageAt.ToLocalTime().ToString("HH:mm"),
            FontSize = 11,
            TextColor = Colors.Gray,
            HorizontalOptions = LayoutOptions.End
        });

        if (chat.UnreadCount > 0)
        {
            var badge = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb("#512BD4"),
                Padding = new Thickness(7, 2),
                HorizontalOptions = LayoutOptions.End,
                Content = new Label
                {
                    Text = chat.UnreadCount.ToString(),
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White
                }
            };
            rightStack.Children.Add(badge);
        }

        grid.Add(avatarBorder, 0, 0);
        grid.Add(centerStack, 1, 0);
        grid.Add(rightStack, 2, 0);

        var openChatTap = new TapGestureRecognizer();

        // Переход в чат с этим пользователем по тапу на карточку диалога
        openChatTap.Tapped += async (s, e) => await Navigation.PushAsync(new ChatPage(_apiService, chat.OtherUserId, chat.OtherUsername, chat.OtherAvatarUrl));
        card.GestureRecognizers.Add(openChatTap);

        card.Content = grid;
        return card;
    }

    // Метод для загрузки изображения по относительному URL и установки его в Image-контрол
    private async Task LoadImageAsync(Image imageControl, string relativeUrl)
    {
        var bytes = await _apiService.GetImageBytesAsync(relativeUrl);
        if (bytes != null && bytes.Length > 0)
        {
            // Используем основной поток для обновления UI из фонового потока
            MainThread.BeginInvokeOnMainThread(() =>
            {
                imageControl.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            });
        }
    }
}