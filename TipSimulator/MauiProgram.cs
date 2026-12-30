using Microsoft.Extensions.Logging;

namespace TipSimulator;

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

		builder.Services.AddSingleton(new Services.TipStorageService(FileSystem.AppDataDirectory));
		builder.Services.AddSingleton(new Services.SettingsService(FileSystem.AppDataDirectory));
		builder.Services.AddSingleton<Services.ILocationProvider, Services.AndroidLocationProvider>();
		builder.Services.AddSingleton<Services.LocationService>();
		builder.Services.AddSingleton<Services.TipPhotoService>();
		builder.Services.AddSingleton<Services.TipSoundService>();
		builder.Services.AddTransient<ViewModels.TipViewModel>();
		builder.Services.AddTransient<ViewModels.HistoryViewModel>();
		builder.Services.AddTransient<ViewModels.StatisticsViewModel>();
		builder.Services.AddTransient<ViewModels.SettingsViewModel>();
		builder.Services.AddTransient<Views.TipPage>();
		builder.Services.AddTransient<Views.HistoryPage>();
		builder.Services.AddTransient<Views.StatisticsPage>();
		builder.Services.AddTransient<Views.SettingsPage>();
		return builder.Build();
	}
}
