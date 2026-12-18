using Microsoft.Extensions.Logging;

namespace RandomTaskManager.Mobile
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<RandomTaskManager.Mobile.Services.ApiService>();
            builder.Services.AddTransient<RandomTaskManager.Mobile.Views.LoginPage>();
            builder.Services.AddTransient<RandomTaskManager.Mobile.Views.TasksPage>();
            builder.Services.AddTransient<RandomTaskManager.Mobile.Views.FeedPage>();
            builder.Services.AddTransient<RandomTaskManager.Mobile.Views.ChatsPage>();
            builder.Services.AddTransient<RandomTaskManager.Mobile.Views.ProfilePage>();

            return builder.Build();
        }
    }
}
