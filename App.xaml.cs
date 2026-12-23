using System.Windows;
using System.Windows.Threading;
using MiniOSD.Models;
using MiniOSD.Services;
using MiniOSD.Views;

namespace MiniOSD;

public partial class App : Application
{
    static App()
    {
        try
        {
            _ = System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.PerMonitorV2);
        }
        catch
        {
            // Ignore if DPI awareness was already configured by host/manifest.
        }
    }

    private const string SingleInstanceMutexName = @"Local\MiniOSD_SingleInstance";
    private const string ShowSettingsEventName = @"Local\MiniOSD_ShowSettings";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _showSettingsEvent;
    private CancellationTokenSource? _ipcCts;

    private SettingsService? _settingsService;
    private AppSettings _settings = new();
    private HardwareMonitorService? _hardwareMonitor;
    private PresentMonService? _presentMon;
    private TrayIconService? _trayIcon;
    private OverlayWindow? _overlayWindow;
    private SettingsWindow? _settingsWindow;
    private DispatcherTimer? _refreshTimer;

    private bool _isRefreshing;
    private bool _isShuttingDown;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        bool isUninstallMode = e.Args.Any(arg =>
            arg.Equals("--uninstall", StringComparison.OrdinalIgnoreCase) ||
            arg.Equals("-uninstall", StringComparison.OrdinalIgnoreCase));

        bool isSetupMode = !isUninstallMode && (
            InstallerService.IsSetupFilename() ||
            e.Args.Any(arg =>
                arg.Equals("--install", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("-install", StringComparison.OrdinalIgnoreCase)));

        if (isUninstallMode || isSetupMode)
        {
            ThemeService.Apply(AppThemeMode.System, notify: false);
            LocalizationService.Apply("auto", notify: false);

            Window window = isUninstallMode ? new UninstallWindow() : new SetupWindow();
            MainWindow = window;
            window.Closed += (_, _) => Shutdown();
            window.Show();
            return;
        }

        bool startMinimizedArg = e.Args.Any(arg =>
            arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase) ||
            arg.Equals("-minimized", StringComparison.OrdinalIgnoreCase));

        _instanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            if (!startMinimizedArg)
                SignalExistingInstanceToShowSettings();

            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }

        StartSingleInstanceListener();

        _settingsService = new SettingsService();
        _settings = _settingsService.Load();
        ThemeService.Apply(_settings.ThemeMode, notify: false);
        ThemeService.ThemeChanged += HandleThemeChanged;
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += HandleSystemUserPreferenceChanged;
        LocalizationService.Apply(_settings.Language, notify: false);
        LocalizationService.LanguageChanged += HandleLanguageChanged;

        _hardwareMonitor = new HardwareMonitorService();
        _presentMon = new PresentMonService();
        _presentMon.SetEnabled(_settings.ShowFps);

        _trayIcon = new TrayIconService(_settings.OverlayVisible);
        _trayIcon.OpenSettingsRequested += ShowSettingsWindow;
        _trayIcon.ToggleOverlayRequested += ToggleOverlayVisibility;
        _trayIcon.ToggleMoveModeRequested += ToggleOverlayMoveMode;
        _trayIcon.ExitRequested += ExitApplication;

        _overlayWindow = new OverlayWindow();
        _overlayWindow.ApplyPosition(_settings.OverlayLeft, _settings.OverlayTop);
        _overlayWindow.ApplyAppearanceAndLayout(_settings);
        _overlayWindow.PositionCommitted += HandleOverlayPositionCommitted;
        _overlayWindow.LockRequested += () => SetOverlayMoveMode(false);
        _overlayWindow.ShutdownRequested += ExitApplication;

        if (_settings.OverlayVisible)
        {
            _overlayWindow.Show();
        }

        _settingsWindow = new SettingsWindow(
            _settings,
            _settingsService.SettingsPath,
            _trayIcon.CreateWindowIconSource(),
            HandleSettingsChanged,
            HandleLivePreview,
            ToggleOverlayVisibility,
            ToggleOverlayMoveMode,
            ExitApplication);

        bool shouldStartMinimized = startMinimizedArg || _settings.StartMinimized;
        if (!shouldStartMinimized)
        {
            _settingsWindow.Show();
        }

        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(Math.Clamp(_settings.RefreshIntervalMs, 100, 5000))
        };
        _refreshTimer.Tick += async (_, _) => await RefreshTelemetryAsync();
        _refreshTimer.Start();

        _ = Task.Run(() => _hardwareMonitor.Initialize())
            .ContinueWith(_ => Dispatcher.BeginInvoke(async () => await RefreshTelemetryAsync()),
                TaskScheduler.Default);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _settingsWindow?.PrepareForShutdown();
        CleanupResources();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        CleanupResources();
        base.OnExit(e);
    }

    private void HandleSystemUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category is Microsoft.Win32.UserPreferenceCategory.General or Microsoft.Win32.UserPreferenceCategory.Color)
        {
            Dispatcher.BeginInvoke(ThemeService.HandleSystemPreferenceChanged);
        }
    }

    private void HandleThemeChanged(bool isDark)
    {
        _trayIcon?.ApplyTheme(isDark);
        _settingsWindow?.ApplyThemeVisuals(isDark);
    }

    private void HandleLanguageChanged()
    {
        _trayIcon?.ApplyLocalization();
        _overlayWindow?.ApplyAppearanceAndLayout(_settings);
        if (_overlayWindow?.IsMoveMode == true)
            _overlayWindow.SetMoveMode(true);
        _ = RefreshTelemetryAsync();
    }

    private void HandleLivePreview()
    {
        _overlayWindow?.ApplyAppearanceAndLayout(_settings);
    }

    private void HandleSettingsChanged()
    {
        _settingsService?.Save(_settings);
        _presentMon?.SetEnabled(_settings.ShowFps);

        if (_refreshTimer is not null)
        {
            var desiredInterval = TimeSpan.FromMilliseconds(Math.Clamp(_settings.RefreshIntervalMs, 100, 5000));
            if (_refreshTimer.Interval != desiredInterval)
                _refreshTimer.Interval = desiredInterval;
        }

        _overlayWindow?.ApplyAppearanceAndLayout(_settings);
        _ = RefreshTelemetryAsync();
    }

    private void ToggleOverlayVisibility()
    {
        _settings.OverlayVisible = !_settings.OverlayVisible;
        _settingsService?.Save(_settings);

        if (_settings.OverlayVisible)
        {
            _overlayWindow?.Show();
        }
        else
        {
            if (_overlayWindow?.IsMoveMode == true)
                SetOverlayMoveMode(false);
            _overlayWindow?.Hide();
        }

        _trayIcon?.UpdateOverlayVisibility(_settings.OverlayVisible);
        _settingsWindow?.UpdateOverlayToggleButton(_settings.OverlayVisible);

        if (_settings.OverlayVisible)
            _ = RefreshTelemetryAsync();
    }

    private void ToggleOverlayMoveMode()
    {
        bool unlock = !(_overlayWindow?.IsMoveMode ?? false);
        SetOverlayMoveMode(unlock);
    }

    private void SetOverlayMoveMode(bool unlock)
    {
        if (unlock && !_settings.OverlayVisible)
        {
            _settings.OverlayVisible = true;
            _settingsService?.Save(_settings);
            _overlayWindow?.Show();
            _trayIcon?.UpdateOverlayVisibility(true);
            _settingsWindow?.UpdateOverlayToggleButton(true);
        }

        _overlayWindow?.SetMoveMode(unlock);
        _trayIcon?.UpdateMoveMode(unlock);
        _settingsWindow?.UpdateMoveModeButton(unlock);
    }

    private void HandleOverlayPositionCommitted(double left, double top)
    {
        _settings.OverlayLeft = Math.Round(left);
        _settings.OverlayTop = Math.Round(top);
        _settingsService?.Save(_settings);
    }

    private void ShowSettingsWindow()
    {
        if (_settingsWindow is null || _isShuttingDown)
            return;

        if (!_settingsWindow.IsVisible)
            _settingsWindow.Show();

        if (_settingsWindow.WindowState == WindowState.Minimized)
            _settingsWindow.WindowState = WindowState.Normal;

        _settingsWindow.Activate();
    }

    private void ExitApplication()
    {
        if (_isShuttingDown)
            return;

        _isShuttingDown = true;
        _settingsWindow?.PrepareForShutdown();
        CleanupResources();
        Shutdown();
    }

    private async Task RefreshTelemetryAsync()
    {
        if (_isRefreshing || _isShuttingDown || _hardwareMonitor is null || _presentMon is null)
            return;

        _isRefreshing = true;
        try
        {
            var hwTask = Task.Run(_hardwareMonitor.ReadSnapshot);
            var pmSnapshot = _presentMon.GetSnapshot();
            var hwSnapshot = await hwTask;

            if (_isShuttingDown)
                return;

            _overlayWindow?.UpdateMetrics(_settings, hwSnapshot, pmSnapshot);
            _settingsWindow?.UpdateStatus(pmSnapshot, hwSnapshot);
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private void StartSingleInstanceListener()
    {
        _showSettingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsEventName);
        _ipcCts = new CancellationTokenSource();
        var token = _ipcCts.Token;

        _ = Task.Run(() =>
        {
            WaitHandle[] handles = [_showSettingsEvent, token.WaitHandle];
            while (!token.IsCancellationRequested)
            {
                int signaled = WaitHandle.WaitAny(handles);
                if (signaled == 0 && !token.IsCancellationRequested)
                {
                    Dispatcher.BeginInvoke(ShowSettingsWindow);
                }
                else
                {
                    break;
                }
            }
        }, token);
    }

    private static void SignalExistingInstanceToShowSettings()
    {
        try
        {
            using var existingEvent = EventWaitHandle.OpenExisting(ShowSettingsEventName);
            existingEvent.Set();
        }
        catch
        {
            // Ignore if the existing instance hasn't created the handle yet.
        }
    }

    private void CleanupResources()
    {
        _isShuttingDown = true;
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= HandleSystemUserPreferenceChanged;
        ThemeService.ThemeChanged -= HandleThemeChanged;
        LocalizationService.LanguageChanged -= HandleLanguageChanged;

        _refreshTimer?.Stop();
        _refreshTimer = null;

        _ipcCts?.Cancel();
        _ipcCts?.Dispose();
        _ipcCts = null;

        _showSettingsEvent?.Dispose();
        _showSettingsEvent = null;

        _trayIcon?.Dispose();
        _trayIcon = null;

        _presentMon?.Dispose();
        _presentMon = null;

        _hardwareMonitor?.Dispose();
        _hardwareMonitor = null;

        if (_instanceMutex is not null)
        {
            try
            {
                _instanceMutex.ReleaseMutex();
            }
            catch
            {
                // Mutex may not be owned if startup exited early.
            }
            _instanceMutex.Dispose();
            _instanceMutex = null;
        }
    }
}
