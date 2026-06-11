using AITranslateStudio.App.Services;
using AITranslateStudio.App.ViewModels;
using AITranslateStudio.Application;
using AITranslateStudio.Editor;
using AITranslateStudio.Infrastructure;
using AITranslateStudio.Providers;
using AITranslateStudio.Application.Stabilization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using System.Windows;
using System.Windows.Threading;

namespace AITranslateStudio.App;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = CreateHostBuilder(e.Args).Build();

        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        await _host.StartAsync();

        var crashRecovery = _host.Services.GetRequiredService<ICrashRecoveryService>();
        var crashState = await crashRecovery.MarkApplicationStartAsync();
        if (crashState.PreviousSessionCrashed)
        {
            Log.Warning("Previous session appears to have ended unexpectedly. StartedAtUtc={StartedAtUtc}", crashState.PreviousStartTimeUtc);
        }

        Log.Information("Application start");

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        Log.Information("Application shutdown");

        if (_host is not null)
        {
            var crashRecovery = _host.Services.GetService<ICrashRecoveryService>();
            if (crashRecovery is not null)
            {
                await crashRecovery.MarkCleanShutdownAsync();
            }

            await _host.StopAsync(TimeSpan.FromSeconds(5));
            _host.Dispose();
        }

        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private static IHostBuilder CreateHostBuilder(string[] args)
    {
        return Host.CreateDefaultBuilder(args)
            .UseSerilog((_, configuration) =>
            {
                configuration
                    .MinimumLevel.Information()
                    .WriteTo.File(
                        path: "logs/app-.log",
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 14);
            })
            .ConfigureServices(services =>
            {
                services
                    .AddApplicationServices()
                    .AddInfrastructureServices()
                    .AddProviderServices()
                    .AddEditorServices()
                    .AddSingleton<IThemeService, ThemeService>()
                    .AddSingleton<INavigationService, NavigationService>()
                    .AddSingleton<IProjectDialogService, ProjectDialogService>()
                    .AddSingleton<MainWindowViewModel>()
                    .AddSingleton<MainWindow>();
            });
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Log.Fatal(e.ExceptionObject as Exception, "Unhandled exception");
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Fatal(e.Exception, "Unhandled dispatcher exception");
    }
}
