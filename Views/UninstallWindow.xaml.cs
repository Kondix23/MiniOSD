using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using MiniOSD.Interop;
using MiniOSD.Services;

namespace MiniOSD.Views;

public partial class UninstallWindow : Window
{
    private readonly SetupStrings _strings;
    private bool _isRemoving;
    private bool _isDone;

    public UninstallWindow()
    {
        InitializeComponent();

        _strings = SetupStrings.Current;
        Icon = TrayIconService.CreateAppLogoSource();
        AppLogoImage.Source = TrayIconService.CreateAppLogoSource();

        Title = _strings.UninstallTitle;
        HeadingText.Text = _strings.UninstallHeading;
        BodyText.Text = _strings.UninstallBody;
        RemoveSettingsCheck.Content = _strings.UninstallRemoveSettings;
        PawnIoNoteText.Text = _strings.UninstallPawnIoNote;
        ProgressLabelText.Text = _strings.UninstallBusyProgress;
        CancelButton.Content = _strings.ButtonCancel;
        ActionButton.Content = _strings.ButtonUninstall;

        ThemeService.ThemeChanged += OnThemeChanged;
        SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
        Closed += (_, _) =>
        {
            ThemeService.ThemeChanged -= OnThemeChanged;
            SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyTitleBarTheme(ThemeService.IsDark);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_isRemoving)
        {
            e.Cancel = true;
            return;
        }

        base.OnClosing(e);
    }

    private void OnSystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color)
            Dispatcher.BeginInvoke(ThemeService.HandleSystemPreferenceChanged);
    }

    private void OnThemeChanged(bool isDark) =>
        Dispatcher.BeginInvoke(() => ApplyTitleBarTheme(isDark));

    private void ApplyTitleBarTheme(bool isDark)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        if (isDark)
            NativeMethods.EnableDarkTitleBar(hwnd);
        else
            NativeMethods.EnableLightTitleBar(hwnd);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_isRemoving)
            Close();
    }

    private async void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isDone)
        {
            Close();
            return;
        }

        _isRemoving = true;
        CancelButton.IsEnabled = false;
        ActionButton.IsEnabled = false;
        RemoveSettingsCheck.IsEnabled = false;
        ProgressPanel.Visibility = Visibility.Visible;

        await InstallerService.UninstallAsync(RemoveSettingsCheck.IsChecked == true);

        _isRemoving = false;
        _isDone = true;

        HeadingText.Text = _strings.UninstallDoneTitle;
        BodyText.Text = _strings.UninstallDoneBody;
        OptionsPanel.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Collapsed;
        CancelButton.Visibility = Visibility.Collapsed;

        ActionButton.Style = (Style)FindResource("PrimaryButtonStyle");
        ActionButton.Content = _strings.ButtonClose;
        ActionButton.IsEnabled = true;
    }
}
