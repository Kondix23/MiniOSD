using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;
using Microsoft.Win32;
using MiniOSD.Interop;
using MiniOSD.Models;
using MiniOSD.Services;

namespace MiniOSD.Views;

public partial class SetupWindow : Window
{
    private enum SetupPage { Intro, Progress, Done, Error }

    private readonly SetupStrings _strings;
    private readonly bool _pawnIoAlreadyInstalled;
    private readonly List<(Border Dot, ShapePath Glyph, TextBlock Label)> _stepRows = [];

    private SetupPage _page = SetupPage.Intro;
    private bool _isInstalling;
    private InstallResult? _installResult;

    public SetupWindow()
    {
        InitializeComponent();

        _strings = SetupStrings.Current;
        _pawnIoAlreadyInstalled = InstallerService.IsPawnIoInstalled();

        Icon = TrayIconService.CreateAppLogoSource();
        AppLogoImage.Source = TrayIconService.CreateAppLogoSource();

        ApplyStrings();
        InstallFolderBox.Text = InstallerService.DefaultInstallDirectory;
        BuildStepChecklist();
        ApplyThemeVisuals(ThemeService.IsDark);
        UpdatePageUi(SetupPage.Intro);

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
        if (_isInstalling)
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

    private void OnThemeChanged(bool isDark)
    {
        Dispatcher.BeginInvoke(() => ApplyThemeVisuals(isDark));
    }

    private void ApplyThemeVisuals(bool isDark)
    {
        ApplyTitleBarTheme(isDark);

        var activeBg = (Brush)FindResource("BgCardBrush");
        var activeBorder = (Brush)FindResource("BorderBrush");
        var activeFg = (Brush)FindResource("AccentStrongBrush");
        var idleFg = (Brush)FindResource("TextMutedBrush");

        if (isDark)
        {
            ThemeSunButton.Background = Brushes.Transparent;
            ThemeSunButton.BorderBrush = Brushes.Transparent;
            ThemeSunButton.BorderThickness = new Thickness(0);
            ThemeSunButton.Foreground = idleFg;

            ThemeMoonButton.Background = activeBg;
            ThemeMoonButton.BorderBrush = activeBorder;
            ThemeMoonButton.BorderThickness = new Thickness(1);
            ThemeMoonButton.Foreground = activeFg;
        }
        else
        {
            ThemeSunButton.Background = activeBg;
            ThemeSunButton.BorderBrush = activeBorder;
            ThemeSunButton.BorderThickness = new Thickness(1);
            ThemeSunButton.Foreground = activeFg;

            ThemeMoonButton.Background = Brushes.Transparent;
            ThemeMoonButton.BorderBrush = Brushes.Transparent;
            ThemeMoonButton.BorderThickness = new Thickness(0);
            ThemeMoonButton.Foreground = idleFg;
        }

        UpdatePawnIoRowAppearance();
    }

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

    private void ThemeSunButton_Click(object sender, RoutedEventArgs e) =>
        ThemeService.Apply(AppThemeMode.Light);

    private void ThemeMoonButton_Click(object sender, RoutedEventArgs e) =>
        ThemeService.Apply(AppThemeMode.Dark);

    private void ThemeToggleCapsule_MouseRightButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e) =>
        ThemeService.Apply(AppThemeMode.System);

    private void ApplyStrings()
    {
        Title = _strings.WindowTitle;
        HeaderTitleText.Text = _strings.HeaderTitle;
        HeaderVersionText.Text = string.Format(_strings.HeaderVersionFormat, InstallerService.AppVersion);
        IntroTaglineText.Text = _strings.IntroTagline;

        SectionComponentsText.Text = _strings.SectionComponents;
        CompAppTitle.Text = _strings.CompApp;
        CompAppSub.Text = _strings.CompAppSub;
        BadgeAppText.Text = _strings.BadgeIncluded;

        CompVcTitle.Text = _strings.CompVc;
        CompVcSub.Text = _strings.CompVcSub;
        BadgeVcText.Text = _strings.BadgeNotNeeded;

        CompPmTitle.Text = _strings.CompPresentMon;
        CompPmSub.Text = _strings.CompPresentMonSub;
        BadgePmText.Text = _strings.BadgeIncluded;

        CompPawnTitle.Text = _strings.CompPawnIo;
        CompPawnSub.Text = _pawnIoAlreadyInstalled ? _strings.CompPawnIoSubInstalled : _strings.CompPawnIoSubMissing;
        BadgePawnText.Text = _pawnIoAlreadyInstalled ? _strings.BadgeInstalled : _strings.BadgeWillInstall;

        SectionOptionsText.Text = _strings.SectionOptions;
        OptDesktopCheck.Content = _strings.OptDesktopShortcut;
        OptStartMenuCheck.Content = _strings.OptStartMenuShortcut;
        OptAutostartCheck.Content = _strings.OptAutostart;
        InstallFolderLabel.Text = _strings.InstallFolderLabel;
        BrowseButton.Content = _strings.ButtonBrowse;

        InstallingTitleText.Text = _strings.InstallingTitle;
        InstallingSubtitleText.Text = _strings.InstallingSubtitle;
        LaunchAfterCheck.Content = _strings.DoneLaunchToggle;
    }

    private void UpdatePawnIoRowAppearance()
    {
        if (_pawnIoAlreadyInstalled)
        {
            PawnIoIconBg.SetResourceReference(Border.BackgroundProperty, "AccentSoftBrush");
            PawnIoIconPath.Data = Geometry.Parse("M 0,4.5 L 3.8,8.2 L 10.5,0.5");
            PawnIoIconPath.Width = 11;
            PawnIoIconPath.Height = 9;
            PawnIoIconPath.SetResourceReference(Shape.StrokeProperty, "AccentStrongBrush");
            BadgePawnBorder.SetResourceReference(Border.BackgroundProperty, "AccentSoftBrush");
            BadgePawnBorder.SetResourceReference(Border.BorderBrushProperty, "AccentBorderBrush");
            BadgePawnText.SetResourceReference(TextBlock.ForegroundProperty, "AccentStrongBrush");
        }
        else
        {
            PawnIoIconBg.SetResourceReference(Border.BackgroundProperty, "BgInputBrush");
            PawnIoIconPath.Data = Geometry.Parse("M 5,0 L 5,7.5 M 1.5,4.5 L 5,8 L 8.5,4.5 M 0,10.5 L 10,10.5");
            PawnIoIconPath.Width = 11;
            PawnIoIconPath.Height = 11;
            PawnIoIconPath.SetResourceReference(Shape.StrokeProperty, "WarningBrush");
            BadgePawnBorder.SetResourceReference(Border.BackgroundProperty, "BgInputBrush");
            BadgePawnBorder.SetResourceReference(Border.BorderBrushProperty, "WarningBrush");
            BadgePawnText.SetResourceReference(TextBlock.ForegroundProperty, "WarningBrush");
        }
    }

    private void BuildStepChecklist()
    {
        StepsListPanel.Children.Clear();
        _stepRows.Clear();

        string[] labels =
        [
            _strings.StepClosingOld,
            _strings.StepCopyingApp,
            _strings.StepExtractingFiles,
            _pawnIoAlreadyInstalled ? _strings.StepPawnIoSkipped : _strings.StepInstallingPawnIo,
            _strings.StepShortcuts,
            _strings.StepRegistering,
            _strings.StepAutostart
        ];

        for (int i = 0; i < labels.Length; i++)
        {
            var row = new Grid { Margin = new Thickness(0, 3.5, 0, 3.5) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var dot = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(1)
            };
            dot.SetResourceReference(Border.BackgroundProperty, "BgInputBrush");
            dot.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");

            var glyph = new ShapePath
            {
                Data = Geometry.Parse("M 0,3.5 L 3.1,6.5 L 8.7,0.5"),
                StrokeThickness = 1.7,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.Uniform,
                Width = 9,
                Height = 7.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            glyph.SetResourceReference(Shape.StrokeProperty, "AccentStrongBrush");
            dot.Child = glyph;

            var text = new TextBlock
            {
                Text = labels[i],
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            text.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");

            Grid.SetColumn(text, 2);
            row.Children.Add(dot);
            row.Children.Add(text);
            StepsListPanel.Children.Add(row);
            _stepRows.Add((dot, glyph, text));
        }
    }

    private void UpdateStepRowStates(int currentStepIndex, bool allComplete = false)
    {
        for (int i = 0; i < _stepRows.Count; i++)
        {
            var (dot, glyph, label) = _stepRows[i];
            if (allComplete || i < currentStepIndex)
            {
                dot.SetResourceReference(Border.BackgroundProperty, "AccentSoftBrush");
                dot.SetResourceReference(Border.BorderBrushProperty, "AccentBorderBrush");
                glyph.Visibility = Visibility.Visible;
                label.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                label.FontWeight = FontWeights.Normal;
            }
            else if (i == currentStepIndex)
            {
                dot.SetResourceReference(Border.BackgroundProperty, "AccentSoftBrush");
                dot.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                glyph.Visibility = Visibility.Collapsed;
                label.SetResourceReference(TextBlock.ForegroundProperty, "AccentStrongBrush");
                label.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                dot.SetResourceReference(Border.BackgroundProperty, "BgInputBrush");
                dot.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                glyph.Visibility = Visibility.Collapsed;
                label.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
                label.FontWeight = FontWeights.Normal;
            }
        }
    }

    private void UpdatePageUi(SetupPage page)
    {
        _page = page;
        IntroPanel.Visibility = page == SetupPage.Intro ? Visibility.Visible : Visibility.Collapsed;
        ProgressPanel.Visibility = page == SetupPage.Progress ? Visibility.Visible : Visibility.Collapsed;
        DonePanel.Visibility = page is SetupPage.Done or SetupPage.Error ? Visibility.Visible : Visibility.Collapsed;

        switch (page)
        {
            case SetupPage.Intro:
                CancelButton.Visibility = Visibility.Visible;
                CancelButton.IsEnabled = true;
                CancelButton.Content = _strings.ButtonCancel;
                PrimaryButton.IsEnabled = true;
                PrimaryButton.Content = _strings.ButtonInstall;
                break;

            case SetupPage.Progress:
                CancelButton.Visibility = Visibility.Visible;
                CancelButton.IsEnabled = false;
                CancelButton.Content = _strings.ButtonCancel;
                PrimaryButton.IsEnabled = false;
                PrimaryButton.Content = _strings.ButtonInstall;
                break;

            case SetupPage.Done:
                CancelButton.Visibility = Visibility.Collapsed;
                PrimaryButton.IsEnabled = true;
                DoneIconCircle.SetResourceReference(Border.BackgroundProperty, "AccentSoftBrush");
                DoneIconCircle.SetResourceReference(Border.BorderBrushProperty, "AccentBorderBrush");
                DoneIconPath.Data = Geometry.Parse("M 0,9 L 8.5,17 L 24.5,0");
                DoneIconPath.Width = 25;
                DoneIconPath.Height = 19;
                DoneIconPath.SetResourceReference(Shape.StrokeProperty, "AccentStrongBrush");
                DoneTitleText.Text = _strings.DoneTitle;
                DoneSubtitleText.Text = _strings.DoneSubtitle;
                DoneLaunchRowBorder.Visibility = Visibility.Visible;

                if (_installResult is { NeedsReboot: true })
                {
                    DoneNoticeBorder.Visibility = Visibility.Visible;
                    DoneNoticeText.Text = _strings.DoneRebootNotice;
                    LaunchAfterCheck.IsChecked = false;
                    PrimaryButton.Content = _strings.ButtonRestartLater;
                }
                else if (_installResult?.PawnIoExitCode is int code and not 0)
                {
                    DoneNoticeBorder.Visibility = Visibility.Visible;
                    DoneNoticeText.Text = string.Format(_strings.DonePawnIoWarnFormat, code);
                    LaunchAfterCheck.IsChecked = true;
                    PrimaryButton.Content = _strings.ButtonFinish;
                }
                else
                {
                    DoneNoticeBorder.Visibility = Visibility.Collapsed;
                    LaunchAfterCheck.IsChecked = true;
                    PrimaryButton.Content = _strings.ButtonFinish;
                }
                break;

            case SetupPage.Error:
                CancelButton.Visibility = Visibility.Visible;
                CancelButton.IsEnabled = true;
                CancelButton.Content = _strings.ButtonBack;
                PrimaryButton.IsEnabled = true;
                PrimaryButton.Content = _strings.ButtonClose;
                DoneIconCircle.SetResourceReference(Border.BackgroundProperty, "DangerBgBrush");
                DoneIconCircle.SetResourceReference(Border.BorderBrushProperty, "DangerBorderBrush");
                DoneIconPath.Data = Geometry.Parse("M 0,0 L 16,16 M 16,0 L 0,16");
                DoneIconPath.Width = 18;
                DoneIconPath.Height = 18;
                DoneIconPath.SetResourceReference(Shape.StrokeProperty, "DangerBrush");
                DoneTitleText.Text = _strings.ErrorTitle;
                DoneSubtitleText.Text = string.Format(
                    _strings.ErrorInstallFailedFormat,
                    _installResult?.ErrorMessage ?? "Unknown error");
                DoneNoticeBorder.Visibility = Visibility.Collapsed;
                DoneLaunchRowBorder.Visibility = Visibility.Collapsed;
                break;
        }
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = _strings.InstallFolderLabel,
            InitialDirectory = Directory.Exists(InstallFolderBox.Text)
                ? InstallFolderBox.Text
                : Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
        };

        if (dialog.ShowDialog(this) == true)
        {
            string selected = dialog.FolderName.TrimEnd(System.IO.Path.DirectorySeparatorChar);
            if (!System.IO.Path.GetFileName(selected).Equals("MiniOSD", StringComparison.OrdinalIgnoreCase))
                selected = System.IO.Path.Combine(selected, "MiniOSD");
            InstallFolderBox.Text = selected;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_page == SetupPage.Error)
        {
            UpdatePageUi(SetupPage.Intro);
            return;
        }

        if (!_isInstalling)
            Close();
    }

    private async void PrimaryButton_Click(object sender, RoutedEventArgs e)
    {
        switch (_page)
        {
            case SetupPage.Intro:
                await RunInstallAsync();
                break;

            case SetupPage.Done:
                if (LaunchAfterCheck.IsChecked == true &&
                    _installResult is { Success: true } result &&
                    File.Exists(result.InstalledExePath))
                {
                    TryLaunchInstalledApp(result.InstalledExePath);
                }
                Close();
                break;

            case SetupPage.Error:
                Close();
                break;
        }
    }

    private async Task RunInstallAsync()
    {
        _isInstalling = true;
        UpdatePageUi(SetupPage.Progress);
        InstallProgressBar.Value = 4;
        ProgressPercentText.Text = "4%";
        ProgressStatusText.Text = _strings.StepClosingOld;
        UpdateStepRowStates(0);

        bool autostart = OptAutostartCheck.IsChecked == true;
        _stepRows[^1].Label.Opacity = autostart ? 1.0 : 0.45;

        var options = new InstallOptions(
            InstallDirectory: InstallFolderBox.Text,
            CreateDesktopShortcut: OptDesktopCheck.IsChecked == true,
            CreateStartMenuShortcut: OptStartMenuCheck.IsChecked == true,
            EnableAutostart: autostart);

        var progress = new Progress<InstallProgress>(p =>
        {
            InstallProgressBar.Value = p.Percent;
            ProgressPercentText.Text = $"{p.Percent}%";
            ProgressStatusText.Text = p.StatusMessage;
            UpdateStepRowStates(p.CompletedStepIndex, allComplete: p.Percent >= 100);
        });

        InstallResult result = await InstallerService.InstallAsync(options, _strings, progress);
        _installResult = result;
        _isInstalling = false;

        if (result.Success)
        {
            await Task.Delay(250);
            UpdatePageUi(SetupPage.Done);
        }
        else
        {
            UpdatePageUi(SetupPage.Error);
        }
    }

    private static void TryLaunchInstalledApp(string exePath)
    {
        try
        {
            var psi = new ProcessStartInfo(exePath)
            {
                UseShellExecute = true,
                WorkingDirectory = System.IO.Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory
            };
            _ = Process.Start(psi);
        }
        catch
        {
            // Ignore launch errors after successful installation.
        }
    }

    /// <summary>
    /// Helper for automated visual verification of all installer states.
    /// </summary>
    internal void PreviewStateForTest(string state)
    {
        switch (state)
        {
            case "progress":
                UpdatePageUi(SetupPage.Progress);
                InstallProgressBar.Value = 65;
                ProgressPercentText.Text = "65%";
                ProgressStatusText.Text = _strings.StepInstallingPawnIo;
                UpdateStepRowStates(3);
                break;
            case "done":
                _installResult = new InstallResult(true, @"C:\Program Files\MiniOSD\MiniOSD.exe", true, false, 0, null);
                UpdatePageUi(SetupPage.Done);
                break;
            case "done-reboot":
                _installResult = new InstallResult(true, @"C:\Program Files\MiniOSD\MiniOSD.exe", true, true, 3010, null);
                UpdatePageUi(SetupPage.Done);
                break;
            default:
                UpdatePageUi(SetupPage.Intro);
                break;
        }
    }
}
