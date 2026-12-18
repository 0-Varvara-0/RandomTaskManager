using RandomTaskManager.Mobile.Models;
using RandomTaskManager.Mobile.Services;

namespace RandomTaskManager.Mobile.Views;

public partial class FeedPage : ContentPage
{
    private readonly ApiService _apiService;
    private byte[]? _selectedPhotoBytes;
    private string? _selectedPhotoFileName;

    public FeedPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    // Обновляем ленту каждый раз при открытии вкладки
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadFeedAsync();
    }

    // Обновление ленты по кнопке "Обновить"
    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadFeedAsync();
    }

    // Выбор фото из галереи для нового поста
    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        try
        {
            var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
            var photo = photos.FirstOrDefault();
            if (photo == null) return;

            // Читаем выбранное фото в массив байтов
            using var stream = await photo.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);

            _selectedPhotoBytes = ms.ToArray();
            _selectedPhotoFileName = photo.FileName;

            // Отображаем превью выбранного фото
            SelectedPhotoPreview.Source = ImageSource.FromStream(() => new MemoryStream(_selectedPhotoBytes));
            SelectedPhotoPreview.IsVisible = true;
            RemovePhotoButton.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка", $"Не удалось выбрать фото: {ex.Message}", "ОК");
        }
    }

    // Отмена выбранного фото
    private void OnRemovePhotoClicked(object sender, EventArgs e)
    {
        ClearSelectedPhoto();
    }

    // Очистка выбранного фото и скрытие превью
    private void ClearSelectedPhoto()
    {
        _selectedPhotoBytes = null;
        _selectedPhotoFileName = null;
        SelectedPhotoPreview.Source = null;
        SelectedPhotoPreview.IsVisible = false;
        RemovePhotoButton.IsVisible = false;
    }

    // Публикация нового поста
    private async void OnPublishClicked(object sender, EventArgs e)
    {
        // Проверяем, что есть либо описание, либо фото
        string description = PostDescriptionEditor.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(description) && _selectedPhotoBytes == null)
        {
            await DisplayAlertAsync("Внимание", "Добавьте описание или выберите фото.", "ОК");
            return;
        }

        SetLoading(true);
        var (post, error) = await _apiService.CreatePostAsync(description, _selectedPhotoBytes, _selectedPhotoFileName);
        SetLoading(false);

        if (post == null)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        PostDescriptionEditor.Text = string.Empty;
        ClearSelectedPhoto();
        await LoadFeedAsync();
    }

    // Загрузка и отрисовка ленты постов
    private async Task LoadFeedAsync()
    {
        // Показываем индикатор загрузки
        var posts = await _apiService.GetFeedAsync();
        FeedContainer.Children.Clear();
        EmptyFeedLabel.IsVisible = posts.Count == 0;

        // Отрисовка каждого поста в виде карточки
        foreach (var post in posts)
        {
            var card = BuildPostCard(post);
            FeedContainer.Children.Add(card);
        }
    }

    // Сборка карточки одного поста
    private Border BuildPostCard(PostResponse post)
    {
        var card = new Border
        {
            // Закруглённые углы и рамка
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Stroke = Colors.LightGray,
            StrokeThickness = 1,
            Padding = 14
        };

        var stack = new VerticalStackLayout { Spacing = 10 };

        // Шапка поста: аватар, имя автора, дата и кнопка удаления (если пост свой)
        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                // Автоматическая ширина для аватара, звёздная ширина для имени и даты, автоматическая ширина для кнопки удаления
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

        // Подгружаем аватар автора поста, если он есть
        if (!string.IsNullOrEmpty(post.AuthorAvatarUrl))
        {
            _ = LoadImageIntoControlAsync(avatarImage, post.AuthorAvatarUrl);
        }

        // Информация об авторе: имя и дата создания поста
        var authorInfo = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 2 };
        authorInfo.Children.Add(new Label
        {
            Text = post.AuthorUsername,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold
        });
        authorInfo.Children.Add(new Label
        {
            Text = post.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
            FontSize = 11,
            TextColor = Colors.Gray
        });

        // Нажатие на аватар или имя автора поста открывает его профиль
        var authorTap = new TapGestureRecognizer();
        authorTap.Tapped += async (s, e) =>
        {
            if (post.IsMyPost)
            {
                await Shell.Current.GoToAsync("//MainTabs/ProfilePage");
            }
            else
            {
                await Navigation.PushAsync(new UserProfilePage(_apiService, post.AuthorId));
            }
        };
        avatarBorder.GestureRecognizers.Add(authorTap); // Добавляем распознавание нажатия на аватар
        authorInfo.GestureRecognizers.Add(authorTap);

        headerGrid.Add(avatarBorder, 0, 0);
        headerGrid.Add(authorInfo, 1, 0);

        if (post.IsMyPost)
        {
            var deletePostBtn = new Button
            {
                Text = "Удалить",
                FontSize = 12,
                BackgroundColor = Colors.Transparent,
                TextColor = Color.FromArgb("#D32F2F"),
                Padding = new Thickness(6, 2),
                HeightRequest = 32
            };
            deletePostBtn.Clicked += async (s, e) => await OnDeletePostClicked(post.Id);
            headerGrid.Add(deletePostBtn, 2, 0);
        }

        stack.Children.Add(headerGrid);

        // Текст поста
        if (!string.IsNullOrWhiteSpace(post.Description))
        {
            stack.Children.Add(new Label
            {
                Text = post.Description,
                FontSize = 14
            });
        }

        // Фотография поста
        if (!string.IsNullOrEmpty(post.ImageUrl))
        {
            var postImage = new Image
            {
                HeightRequest = 240,
                Aspect = Aspect.AspectFill,
                BackgroundColor = Color.FromArgb("#F5F5F5")
            };
            var imageBorder = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                StrokeThickness = 0,
                Content = postImage
            };
            stack.Children.Add(imageBorder);
            _ = LoadImageIntoControlAsync(postImage, post.ImageUrl);
        }

        // Панель действий: лайк и комментирование
        var actionsRow = new HorizontalStackLayout { Spacing = 10 };

        var likeBtn = new Button
        {
            Text = post.IsLikedByMe ? $"❤️ {post.LikesCount}" : $"🤍 {post.LikesCount}",
            FontSize = 13,
            BackgroundColor = post.IsLikedByMe ? Color.FromArgb("#FCE4EC") : Color.FromArgb("#F3F3F3"),
            TextColor = Colors.Black,
            Padding = new Thickness(12, 4),
            HeightRequest = 36
        };
        likeBtn.Clicked += async (s, e) =>
        {
            var (res, error) = await _apiService.ToggleLikeAsync(post.Id);
            if (res == null)
            {
                await DisplayAlertAsync("Ошибка", error, "ОК");
                return;
            }
            likeBtn.Text = res.IsLiked ? $"❤️ {res.LikesCount}" : $"🤍 {res.LikesCount}";
            likeBtn.BackgroundColor = res.IsLiked ? Color.FromArgb("#FCE4EC") : Color.FromArgb("#F3F3F3");
        };

        var commentBtn = new Button
        {
            Text = $"💬 Комментировать ({post.Comments.Count})",
            FontSize = 13,
            BackgroundColor = Color.FromArgb("#EFE9FF"),
            TextColor = Color.FromArgb("#512BD4"),
            Padding = new Thickness(12, 4),
            HeightRequest = 36
        };
        commentBtn.Clicked += async (s, e) => await OnAddCommentClicked(post.Id);

        actionsRow.Children.Add(likeBtn);
        actionsRow.Children.Add(commentBtn);
        stack.Children.Add(actionsRow);

        // Список комментариев к посту
        if (post.Comments.Count > 0)
        {
            stack.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#EEEEEE") });

            // Комментарии отображаются в виде вертикального стека
            var commentsStack = new VerticalStackLayout { Spacing = 6 };
            foreach (var comment in post.Comments)
            {
                var commentGrid = new Grid
                {
                    // Две колонки: текст комментария и кнопка удаления (если можно удалить)
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    }
                };

                // Текст комментария: имя автора, дата и текст
                var commentText = new VerticalStackLayout { Spacing = 1 };
                commentText.Children.Add(new Label
                {
                    Text = $"{comment.AuthorUsername} • {comment.CreatedAt.ToLocalTime():dd.MM HH:mm}",
                    FontSize = 12,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#512BD4")
                });
                commentText.Children.Add(new Label
                {
                    Text = comment.Text,
                    FontSize = 13
                });

                commentGrid.Add(commentText, 0, 0);

                if (comment.CanDelete)
                {
                    var delCommentBtn = new Button
                    {
                        Text = "✕",
                        FontSize = 12,
                        BackgroundColor = Colors.Transparent,
                        TextColor = Color.FromArgb("#D32F2F"),
                        Padding = new Thickness(6, 0),
                        HeightRequest = 28,
                        VerticalOptions = LayoutOptions.Start
                    };
                    delCommentBtn.Clicked += async (s, e) => await OnDeleteCommentClicked(comment.Id);
                    commentGrid.Add(delCommentBtn, 1, 0);
                }

                commentsStack.Children.Add(commentGrid);
            }

            stack.Children.Add(commentsStack);
        }

        card.Content = stack;
        return card;
    }

    // Асинхронная подгрузка картинки байтами
    private async Task LoadImageIntoControlAsync(Image imageControl, string relativeUrl)
    {
        var bytes = await _apiService.GetImageBytesAsync(relativeUrl);
        if (bytes != null && bytes.Length > 0)
        {
            // Обновляем UI на главном потоке, чтобы избежать ошибок доступа к элементам управления из фонового потока
            MainThread.BeginInvokeOnMainThread(() =>
            {
                imageControl.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            });
        }
    }

    // Добавление комментария через диалоговое окно
    private async Task OnAddCommentClicked(int postId)
    {
        string? text = await DisplayPromptAsync(
            "Новый комментарий",
            "Напишите комментарий к посту:",
            "Отправить",
            "Отмена");

        if (string.IsNullOrWhiteSpace(text)) return;

        var (comment, error) = await _apiService.AddCommentAsync(postId, text);
        if (comment == null)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }
        await LoadFeedAsync();
    }

    // Удаление поста с подтверждением
    private async Task OnDeletePostClicked(int postId)
    {
        bool confirm = await DisplayAlertAsync("Удаление", "Удалить этот пост?", "Удалить", "Отмена");
        if (!confirm) return;

        var (success, error) = await _apiService.DeletePostAsync(postId);
        if (!success)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        await LoadFeedAsync();
    }

    // Удаление комментария с подтверждением
    private async Task OnDeleteCommentClicked(int commentId)
    {
        bool confirm = await DisplayAlertAsync("Удаление", "Удалить этот комментарий?", "Удалить", "Отмена");
        if (!confirm) return;

        var (success, error) = await _apiService.DeleteCommentAsync(commentId);
        if (!success)
        {
            await DisplayAlertAsync("Ошибка", error, "ОК");
            return;
        }

        await LoadFeedAsync();
    }

    // Установка состояния загрузки: показываем или скрываем индикатор и блокируем кнопку публикации
    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
        PublishButton.IsEnabled = !isLoading;
    }
}