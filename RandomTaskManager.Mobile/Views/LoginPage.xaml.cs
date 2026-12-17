using RandomTaskManager.Mobile.Services;

namespace RandomTaskManager.Mobile.Views;

public partial class LoginPage : ContentPage
{
    private readonly ApiService _apiService;
    private bool _isRegisterMode = false;

    public LoginPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
    }

    // Переключение между режимами «Вход» и «Регистрация»
    private void OnToggleModeClicked(object sender, EventArgs e)
    {
        _isRegisterMode = !_isRegisterMode;
        ErrorLabel.IsVisible = false;

        if (_isRegisterMode) // Если пользователь выбирает режим регистрации
        {
            SubtitleLabel.Text = "Создайте новый аккаунт";
            UsernameEntry.IsVisible = true;
            SubmitButton.Text = "Зарегистрироваться";
            ToggleModeButton.Text = "Уже есть аккаунт? Войти";
        }
        else // Если пользователь выбирает режим входа
        {
            SubtitleLabel.Text = "Войдите в аккаунт";
            UsernameEntry.IsVisible = false;
            SubmitButton.Text = "Войти";
            ToggleModeButton.Text = "Нет аккаунта? Зарегистрироваться";
        }
    }

    // Нажатие на кнопку «Войти» / «Зарегистрироваться»
    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        string email = EmailEntry.Text?.Trim() ?? string.Empty;
        string password = PasswordEntry.Text ?? string.Empty;
        string username = UsernameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowError("Заполните email и пароль.");
            return;
        }

        if (_isRegisterMode && string.IsNullOrEmpty(username))
        {
            ShowError("Введите имя пользователя.");
            return;
        }

        SetLoading(true);

        // В зависимости от режима вызываем соответствующий метод API
        var result = _isRegisterMode ? await _apiService.RegisterAsync(username, email, password) : await _apiService.LoginAsync(email, password);

        SetLoading(false);

        if (result.Success)
        {
            // После успешного входа переходим на главный экран (вкладки Tasks / Profile)
            await Shell.Current.GoToAsync("//MainTabs");
        }
        else
        {
            ShowError(result.ErrorMessage);
        }
    }

    // Показать сообщение об ошибке
    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    // Управление индикатором загрузки и состоянием кнопок
    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
        SubmitButton.IsEnabled = !isLoading;
        ToggleModeButton.IsEnabled = !isLoading;
    }
}