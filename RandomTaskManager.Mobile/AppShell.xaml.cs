namespace RandomTaskManager.Mobile
{
    public partial class AppShell : Shell
    {
        #if WINDOWS
            private readonly HashSet<Microsoft.UI.Xaml.Controls.NavigationView> _hookedNavViews = new();
        #endif

        public AppShell()
        {
            InitializeComponent();
        }

        protected override async void OnNavigated(ShellNavigatedEventArgs args)
        {
            base.OnNavigated(args);

            #if WINDOWS
                // Подписываемся на повторное нажатие по уже активной вкладке в Windows
                Dispatcher.Dispatch(HookWindowsTabClicks);
            #endif

            // Если перешли на вкладку "Чаты", а поверх неё остались открыты чат или профиль — возвращаем на список чатов
            if ((args.Source == ShellNavigationSource.ShellSectionChanged ||
                 args.Source == ShellNavigationSource.ShellContentChanged ||
                 args.Source == ShellNavigationSource.ShellItemChanged) &&
                CurrentState?.Location?.OriginalString.Contains("ChatsPage", StringComparison.OrdinalIgnoreCase) == true &&
                Navigation.NavigationStack.Count > 1)
            {
                await Navigation.PopToRootAsync(false);
            }
        }

        #if WINDOWS
            private void HookWindowsTabClicks()
            {
                if (Handler?.PlatformView is not Microsoft.UI.Xaml.DependencyObject root)
                    return;

                foreach (var navView in FindVisualChildren<Microsoft.UI.Xaml.Controls.NavigationView>(root))
                {
                    if (_hookedNavViews.Add(navView))
                    {
                        navView.ItemInvoked += OnWindowsNavItemInvoked;
                    }
                }
            }

            private async void OnWindowsNavItemInvoked(
                Microsoft.UI.Xaml.Controls.NavigationView sender,
                Microsoft.UI.Xaml.Controls.NavigationViewItemInvokedEventArgs args)
            {
                bool isChatsTab =
                    (args.InvokedItem is BaseShellItem item &&
                        (item.Title == "Чаты" || item.Route?.Contains("ChatsPage", StringComparison.OrdinalIgnoreCase) == true)) ||
                    (args.InvokedItemContainer?.DataContext is BaseShellItem dcItem &&
                        (dcItem.Title == "Чаты" || dcItem.Route?.Contains("ChatsPage", StringComparison.OrdinalIgnoreCase) == true)) ||
                    string.Equals(args.InvokedItem?.ToString(), "Чаты", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(args.InvokedItemContainer?.Content?.ToString(), "Чаты", StringComparison.OrdinalIgnoreCase);

                if (isChatsTab &&
                    CurrentState?.Location?.OriginalString.Contains("ChatsPage", StringComparison.OrdinalIgnoreCase) == true &&
                    Navigation.NavigationStack.Count > 1)
                {
                    await Navigation.PopToRootAsync(false);
                }
            }

            private static IEnumerable<T> FindVisualChildren<T>(Microsoft.UI.Xaml.DependencyObject parent)
                where T : Microsoft.UI.Xaml.DependencyObject
            {
                if (parent is T match)
                    yield return match;

                int count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent);
                for (int i = 0; i < count; i++)
                {
                    var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);
                    foreach (var descendant in FindVisualChildren<T>(child))
                    {
                        yield return descendant;
                    }
                }
            }
        #endif
    }
}