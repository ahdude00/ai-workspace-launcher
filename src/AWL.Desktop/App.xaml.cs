using System.Globalization;
using System.Windows;
using Microsoft.Win32;
using AWL.Core.Setup;
using AWL.Core.Configuration;
using AWL.Core.Shell;
using AWL.Infrastructure.Ipc;
using AWL.Desktop.Messages;
using AWL.Desktop.Resources;
using AWL.Desktop.Services;
using AWL.Desktop.ViewModels;
using AWL.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AWL.Desktop;

/// <summary>
/// Composition root: builds the host, shows the main window, disposes the host on exit.
/// </summary>
public partial class App : Application
{
    private static readonly TimeSpan ForwardTimeout = TimeSpan.FromSeconds(5);

    private ThemePreference _theme;
    private ResourceDictionary? _palette;
    private IHost? _host;
    private GlobalExceptionHandler? _exceptionHandler;
    private SingleInstanceLock? _instanceLock;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--uninstall-cleanup", ..])
        {
            Shutdown(await UninstallCleanup.RunAsync(e.Args));
            return;
        }
        CancellationToken stopping = default;

        // SAG-04: only known flags with absolute, existing, non-device paths. Anything else just activates AWL.
        var parsed = LaunchArgumentParser.Parse(e.Args);
        LaunchRequest request = parsed.IsSuccess ? parsed.Value : LaunchRequest.Activate;

        // SAG-05: a second AWL hands its request to the running one and exits without opening a window.
        _instanceLock = SingleInstanceLock.TryAcquire();
        if (_instanceLock is null)
        {
            if (!parsed.IsSuccess)
            {
                ShowError(Message(parsed.Error.UserMessageKey));
            }
            ForegroundHandoff.AllowAny();
            if (!await NamedPipeLaunchRequestSource.TrySendAsync(request, ForwardTimeout))
            {
                ShowError(Strings.AlreadyRunningNoAnswer);
            }
            Shutdown(0);
            return;
        }

        try
        {
            _host = AppHost.Build([]);
            ILogger<App> logger = _host.Services.GetRequiredService<ILogger<App>>();
            _exceptionHandler = new GlobalExceptionHandler(
                Dispatcher, logger, () => ShowError(Strings.UnexpectedErrorMessage));

            string version = DesktopModule.ReadVersion();
            LogStartup(logger, version);

            // Subscribe before the pipe listener starts so that no forwarded request is lost.
            var launches = _host.Services.GetRequiredService<LaunchRequestCoordinator>();
            _host.Start();
            stopping = _host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
            StringResources.AddTo(Resources);
            ApplyTheme(_host.Services.GetRequiredService<IAwlSettingsStore>().Load().Theme);
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            var window = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = window;
            MainWindow.Show();
            if (!parsed.IsSuccess)
            {
                ShowError(Message(parsed.Error.UserMessageKey));
            }
            await launches.SubmitAsync(request);

            _host.Services.GetRequiredService<SessionChangeRelay>();
            var settings = _host.Services.GetRequiredService<IAwlSettingsStore>();
            bool firstRun = settings.Load().SetupSteps.GetValueOrDefault("login") != SetupStepStatus.Completed;
            await _host.Services.GetRequiredService<SetupRunner>().RunAsync(firstRun, stopping);
            if (!stopping.IsCancellationRequested)
            {
                await _host.Services.GetRequiredService<MainWindowViewModel>().InitializeAsync(stopping);
                await launches.MarkReadyAsync();
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The user closed AWL during setup.
        }
        catch (Exception exception)
        {
            _exceptionHandler?.LogStartupFailure(exception);
            ShowError(Strings.StartupErrorMessage);
            Shutdown(1);
        }
    }

    internal void ApplyTheme(ThemePreference preference)
    {
        _theme = preference;
        bool dark = preference == ThemePreference.Dark ||
            (preference == ThemePreference.System && Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1) is 0);
        var source = new Uri(dark ? "Resources/Dark.xaml" : "Resources/Light.xaml", UriKind.Relative);
        if (_palette?.Source == source)
        {
            return;
        }
#pragma warning disable WPF0001 // WPF exposes application-wide Fluent control themes through ThemeMode.
        ThemeMode = dark ? System.Windows.ThemeMode.Dark : System.Windows.ThemeMode.Light;
#pragma warning restore WPF0001
        var palette = new ResourceDictionary { Source = source };
        Resources.MergedDictionaries.Add(palette);
        if (_palette is not null)
        {
            Resources.MergedDictionaries.Remove(_palette);
        }
        _palette = palette;
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) =>
        Dispatcher.InvokeAsync(() =>
        {
            if (_theme == ThemePreference.System)
            {
                ApplyTheme(_theme);
            }
        });

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Services.GetService<IHostApplicationLifetime>()?.StopApplication();
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _exceptionHandler?.Detach();
        _host?.Dispose();
        _instanceLock?.Dispose();
        base.OnExit(e);
    }

    private static string Message(string key) =>
        Strings.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? Strings.StartupErrorMessage;

    private void ShowError(string message)
    {
        if (MainWindow is { IsVisible: true } owner)
        {
            MessageBox.Show(owner, message, Strings.UnexpectedErrorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        MessageBox.Show(message, Strings.UnexpectedErrorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    [LoggerMessage(EventId = 1000, Level = LogLevel.Information, Message = "AWL starting. Version: {Version}")]
    private static partial void LogStartup(ILogger logger, string version);
}
