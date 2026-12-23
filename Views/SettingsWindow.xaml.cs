using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;
using MiniOSD.Interop;
using MiniOSD.Models;
using MiniOSD.Services;

namespace MiniOSD.Views;

public partial class SettingsWindow : Window
{
    private const string DragFormat = "MiniOSD.MetricItem";

    private static readonly string[] PresetColors =
    [
        "#0A0C10",
        "#1E2430",
        "#0F172A",
        "#1E1233",
        "#0C221B",
        "#2A1116"
    ];

    private static readonly DropShadowEffect PreviewShadow = CreatePreviewShadow();

    private readonly AppSettings _settings;
    private readonly string _settingsPath;
    private readonly Action _onSettingsChanged;
    private readonly Action _onLivePreview;
    private readonly Action _onToggleOverlay;
    private readonly Action _onToggleMoveMode;
    private readonly Action _onExitRequested;
    private readonly ObservableCollection<MetricItemVm> _metricItems = [];
    private readonly List<Border> _swatchBorders = [];

    private RamFormatOption[] _ramFormats = [];
    private LanguageOption[] _languageOptions = [];
    private PresentMonSnapshot? _lastPmSnapshot;
    private HardwareSnapshot? _lastHwSnapshot;
    private HwndSource? _hwndSource;
    private bool _isMoveModeUnlocked;

    private bool _suppressEvents = true;
    private bool _allowClose;

    private Point _dragStartPoint;
    private MetricItemVm? _draggedItem;
    private bool _isDragging;

    public SettingsWindow(
        AppSettings settings,
        string settingsPath,
        ImageSource windowIcon,
        Action onSettingsChanged,
        Action onLivePreview,
        Action onToggleOverlay,
        Action onToggleMoveMode,
        Action onExitRequested)
    {
        _settings = settings;
        _settingsPath = settingsPath;
        _onSettingsChanged = onSettingsChanged;
        _onLivePreview = onLivePreview;
        _onToggleOverlay = onToggleOverlay;
        _onToggleMoveMode = onToggleMoveMode;
        _onExitRequested = onExitRequested;

        InitializeComponent();
        Width = Math.Min(940, Math.Max(760, SystemParameters.WorkArea.Width - 32));
        MaxHeight = Math.Max(480, SystemParameters.WorkArea.Height - 28);
        Icon = windowIcon;
        AppLogoImage.Source = TrayIconService.CreateAppLogoSource();

        MetricsList.ItemsSource = _metricItems;

        BuildColorSwatches();
        ApplyLocalization();
        LoadSettingsIntoControls();
        ApplyThemeVisuals(ThemeService.IsDark);
    }

    public void ApplyThemeVisuals(bool isDark)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            if (isDark)
                NativeMethods.EnableDarkTitleBar(hwnd);
            else
                NativeMethods.EnableLightTitleBar(hwnd);
        }

        UpdateThemeToggleVisuals(isDark);
        UpdateMoveModeButton(_isMoveModeUnlocked);
        UpdateAppearanceControls();
        UpdateRefreshReadouts();

        if (_lastPmSnapshot is not null && _lastHwSnapshot is not null)
            UpdateStatus(_lastPmSnapshot, _lastHwSnapshot);
    }

    private void UpdateThemeToggleVisuals(bool isDark)
    {
        var activeBg = (Brush)FindResource("BgCardBrush");
        var activeBorder = (Brush)FindResource("BorderBrush");
        var activeFg = (Brush)FindResource("AccentStrongBrush");
        var idleFg = (Brush)FindResource("TextMutedBrush");

        if (isDark)
        {
            ThemeMoonButton.Background = activeBg;
            ThemeMoonButton.BorderBrush = activeBorder;
            ThemeMoonButton.BorderThickness = new Thickness(0.75);
            ThemeMoonButton.Foreground = activeFg;

            ThemeSunButton.Background = Brushes.Transparent;
            ThemeSunButton.BorderBrush = Brushes.Transparent;
            ThemeSunButton.BorderThickness = new Thickness(0.75);
            ThemeSunButton.Foreground = idleFg;
        }
        else
        {
            ThemeSunButton.Background = activeBg;
            ThemeSunButton.BorderBrush = activeBorder;
            ThemeSunButton.BorderThickness = new Thickness(0.75);
            ThemeSunButton.Foreground = activeFg;

            ThemeMoonButton.Background = Brushes.Transparent;
            ThemeMoonButton.BorderBrush = Brushes.Transparent;
            ThemeMoonButton.BorderThickness = new Thickness(0.75);
            ThemeMoonButton.Foreground = idleFg;
        }

        var s = LocalizationService.Current;
        string activeName = isDark ? s.ThemeDark : s.ThemeLight;
        string modeDesc = _settings.ThemeMode == AppThemeMode.System
            ? LocalizationService.Format(s.ThemeSystemFormat, activeName)
            : activeName;
        ThemeToggleCapsule.ToolTip = LocalizationService.Format(s.ThemeToggleTooltipFormat, modeDesc);
    }

    private void ThemeSunButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.ThemeMode = AppThemeMode.Light;
        ThemeService.Apply(AppThemeMode.Light);
        _onSettingsChanged();
    }

    private void ThemeMoonButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.ThemeMode = AppThemeMode.Dark;
        ThemeService.Apply(AppThemeMode.Dark);
        _onSettingsChanged();
    }

    private void ThemeToggleCapsule_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        _settings.ThemeMode = AppThemeMode.System;
        ThemeService.Apply(AppThemeMode.System);
        _onSettingsChanged();
    }

    public void PrepareForShutdown()
    {
        _allowClose = true;
    }

    public void UpdateOverlayToggleButton(bool overlayVisible)
    {
        var s = LocalizationService.Current;
        ToggleOverlayButton.Content = overlayVisible ? s.ButtonHideOverlay : s.ButtonShowOverlay;
    }

    public void UpdateMoveModeButton(bool isUnlocked)
    {
        _isMoveModeUnlocked = isUnlocked;
        var s = LocalizationService.Current;
        ToggleMoveModeButton.Content = isUnlocked ? s.ButtonLockPosition : s.ButtonUnlockPosition;
        MoveModeHintText.Text = s.MoveModeHint;
        MoveModeHintBanner.Visibility = isUnlocked ? Visibility.Visible : Visibility.Collapsed;

        if (isUnlocked)
        {
            ToggleMoveModeButton.Background = (Brush)FindResource("AccentSoftBrush");
            ToggleMoveModeButton.BorderBrush = (Brush)FindResource("AccentBrush");
            ToggleMoveModeButton.Foreground = (Brush)FindResource("AccentStrongBrush");
        }
        else
        {
            ToggleMoveModeButton.ClearValue(BackgroundProperty);
            ToggleMoveModeButton.ClearValue(BorderBrushProperty);
            ToggleMoveModeButton.ClearValue(ForegroundProperty);
        }
    }

    public void UpdateStatus(PresentMonSnapshot pm, HardwareSnapshot hw)
    {
        _lastPmSnapshot = pm;
        _lastHwSnapshot = hw;

        var s = LocalizationService.Current;

        bool isDark = ThemeService.IsDark;

        if (hw.IsSensorError && !string.IsNullOrWhiteSpace(hw.ErrorMessage))
        {
            PawnIoButton.Visibility = Visibility.Collapsed;
            StatusDot.Fill = (Brush)FindResource("WarningBrush");
            SetStatusBannerTone(
                isDark ? Color.FromRgb(0x33, 0x26, 0x11) : Color.FromRgb(0xFF, 0xFB, 0xEB),
                isDark ? Color.FromRgb(0x6B, 0x4E, 0x1A) : Color.FromRgb(0xFD, 0xE6, 0x8A),
                isDark ? Color.FromRgb(0xFC, 0xD3, 0x4D) : Color.FromRgb(0x92, 0x40, 0x0E));
            StatusText.Text = LocalizationService.Format(s.StatusSensorErrorFormat, hw.ErrorMessage);
            return;
        }

        if (_settings.ShowCpuTemp && (!hw.CpuTempC.HasValue || hw.CpuTempC.Value <= 0f) && !IsPawnIoInstalled())
        {
            PawnIoButton.Visibility = Visibility.Visible;
            StatusDot.Fill = (Brush)FindResource("WarningBrush");
            SetStatusBannerTone(
                isDark ? Color.FromRgb(0x33, 0x26, 0x11) : Color.FromRgb(0xFF, 0xFB, 0xEB),
                isDark ? Color.FromRgb(0x6B, 0x4E, 0x1A) : Color.FromRgb(0xFD, 0xE6, 0x8A),
                isDark ? Color.FromRgb(0xFC, 0xD3, 0x4D) : Color.FromRgb(0x92, 0x40, 0x0E));
            StatusText.Text = s.StatusPawnIoMissing;
            return;
        }

        PawnIoButton.Visibility = Visibility.Collapsed;

        switch (pm.Status)
        {
            case PresentMonStatus.Running:
                StatusDot.Fill = (Brush)FindResource("SuccessBrush");
                SetStatusBannerTone(
                    isDark ? Color.FromRgb(0x13, 0x2D, 0x21) : Color.FromRgb(0xEC, 0xFD, 0xF5),
                    isDark ? Color.FromRgb(0x20, 0x52, 0x39) : Color.FromRgb(0xBB, 0xF7, 0xD0),
                    isDark ? Color.FromRgb(0x86, 0xEF, 0xAC) : Color.FromRgb(0x16, 0x65, 0x34));
                StatusText.Text = pm.Fps.HasValue
                    ? LocalizationService.Format(s.StatusPresentMonActiveFpsFormat, Math.Round(pm.Fps.Value))
                    : s.StatusPresentMonActiveWaiting;
                break;

            case PresentMonStatus.Starting:
                StatusDot.Fill = (Brush)FindResource("AccentBrush");
                SetStatusBannerTone(
                    isDark ? Color.FromRgb(0x12, 0x2E, 0x2B) : Color.FromRgb(0xF0, 0xFD, 0xFA),
                    isDark ? Color.FromRgb(0x21, 0x57, 0x50) : Color.FromRgb(0x99, 0xF6, 0xE4),
                    isDark ? Color.FromRgb(0x5E, 0xEA, 0xD4) : Color.FromRgb(0x0F, 0x76, 0x6E));
                StatusText.Text = s.StatusPresentMonStarting;
                break;

            case PresentMonStatus.MissingExecutable:
                StatusDot.Fill = (Brush)FindResource("WarningBrush");
                SetStatusBannerTone(
                    isDark ? Color.FromRgb(0x33, 0x26, 0x11) : Color.FromRgb(0xFF, 0xFB, 0xEB),
                    isDark ? Color.FromRgb(0x6B, 0x4E, 0x1A) : Color.FromRgb(0xFD, 0xE6, 0x8A),
                    isDark ? Color.FromRgb(0xFC, 0xD3, 0x4D) : Color.FromRgb(0x92, 0x40, 0x0E));
                StatusText.Text = s.StatusPresentMonMissing;
                break;

            case PresentMonStatus.Error:
                StatusDot.Fill = (Brush)FindResource("DangerBrush");
                SetStatusBannerTone(
                    isDark ? Color.FromRgb(0x36, 0x1B, 0x1F) : Color.FromRgb(0xFE, 0xF2, 0xF2),
                    isDark ? Color.FromRgb(0x6B, 0x2C, 0x35) : Color.FromRgb(0xFE, 0xCA, 0xCA),
                    isDark ? Color.FromRgb(0xFC, 0xA5, 0xA5) : Color.FromRgb(0x99, 0x1B, 0x1B));
                StatusText.Text = string.IsNullOrWhiteSpace(pm.DetailMessage)
                    ? s.StatusPresentMonErrorDefault
                    : LocalizationService.Format(s.StatusPresentMonErrorFormat, pm.DetailMessage);
                break;

            default:
                StatusDot.Fill = (Brush)FindResource("TextMutedBrush");
                SetStatusBannerTone(
                    isDark ? Color.FromRgb(0x1C, 0x1F, 0x26) : Colors.White,
                    isDark ? Color.FromRgb(0x2C, 0x32, 0x3E) : Color.FromRgb(0xE5, 0xE7, 0xEB),
                    isDark ? Color.FromRgb(0xA1, 0xAA, 0xB8) : Color.FromRgb(0x6B, 0x72, 0x80));
                StatusText.Text = s.StatusFpsDisabled;
                break;
        }
    }

    private void SetStatusBannerTone(Color bg, Color border, Color text)
    {
        StatusBanner.Background = new SolidColorBrush(bg);
        StatusBanner.BorderBrush = new SolidColorBrush(border);
        StatusText.Foreground = new SolidColorBrush(text);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (ThemeService.IsDark)
            NativeMethods.EnableDarkTitleBar(hwnd);
        else
            NativeMethods.EnableLightTitleBar(hwnd);

        _hwndSource = HwndSource.FromHwnd(hwnd);
        _hwndSource?.AddHook(WndProc);
    }

    protected override void OnClosed(EventArgs e)
    {
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = null;
        base.OnClosed(e);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_QUERYENDSESSION &&
            (lParam.ToInt64() & NativeMethods.ENDSESSION_CLOSEAPP) != 0)
        {
            handled = true;
            return new IntPtr(1);
        }

        if (msg == NativeMethods.WM_ENDSESSION &&
            wParam != IntPtr.Zero &&
            (lParam.ToInt64() & NativeMethods.ENDSESSION_CLOSEAPP) != 0)
        {
            _allowClose = true;
            handled = true;
            _onExitRequested();
            return IntPtr.Zero;
        }

        return IntPtr.Zero;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose && _settings.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);

        if (!_allowClose)
            _onExitRequested();
    }

    private void ApplyLocalization()
    {
        var s = LocalizationService.Current;
        bool wasSuppressed = _suppressEvents;
        _suppressEvents = true;
        try
        {
            Title = s.SettingsTitle;
            HeaderSubtitleText.Text = s.HeaderSubtitle;
            PawnIoButton.Content = s.ButtonGetPawnIo;
            PawnIoButton.ToolTip = s.TooltipGetPawnIo;

            SectionMetricsTitleText.Text = s.SectionMetricsTitle;
            SectionMetricsHintText.Text = s.SectionMetricsHint;
            RamFormatLabelText.Text = s.RamFormatLabel;
            ResetColorsButton.Content = s.ButtonResetColors;
            ResetColorsButton.ToolTip = s.TooltipResetColors;

            SectionAppearanceTitleText.Text = s.SectionAppearanceTitle;
            BgOpacityLabelText.Text = s.BgOpacityLabel;
            PresetBgNoneBtn.Content = s.PresetBgNone;
            PresetBgLightBtn.Content = s.PresetBgLight;
            PresetBgMediumBtn.Content = s.PresetBgMedium;
            PresetBgDarkBtn.Content = s.PresetBgDark;
            BgColorLabelText.Text = s.BgColorLabel;
            CustomBgColorButton.Content = s.ButtonCustomColor;
            TextShadowLabel.Text = s.CheckTextShadow;
            ShowBorderLabel.Text = s.CheckThinBorder;
            FontSizeLabelText.Text = s.FontSizeLabel;

            SectionRefreshTitleText.Text = s.SectionRefreshTitle;

            SectionSystemTitleText.Text = s.SectionSystemTitle;
            LanguageLabelText.Text = s.LanguageLabel;
            StartWithWindowsLabel.Text = s.CheckStartWithWindows;
            StartWithWindowsSubLabel.Text = s.CheckStartWithWindowsSub;
            StartMinimizedLabel.Text = s.CheckStartMinimized;
            StartMinimizedSubLabel.Text = s.CheckStartMinimizedSub;
            MinimizeToTrayLabel.Text = s.CheckMinimizeToTray;
            MinimizeToTraySubLabel.Text = s.CheckMinimizeToTraySub;

            CloseButton.Content = s.ButtonClose;
            SettingsPathText.Text = LocalizationService.Format(s.ConfigPathFormat, _settingsPath);

            // Rebuild localized RAM format options while keeping current selection.
            _ramFormats =
            [
                new(RamDisplayFormat.UsedGb, s.RamFormatUsedGb, "12.0 GB"),
                new(RamDisplayFormat.Percent, s.RamFormatPercent, "38%"),
                new(RamDisplayFormat.UsedGbAndPercent, s.RamFormatUsedGbAndPercent, "12.0 GB 38%"),
                new(RamDisplayFormat.UsedOfTotal, s.RamFormatUsedOfTotal, "12.0/31.9 GB"),
                new(RamDisplayFormat.UsedOfTotalAndPercent, s.RamFormatFull, "12.0/31.9 GB (38%)")
            ];
            RamFormatCombo.ItemsSource = _ramFormats;
            RamFormatCombo.SelectedItem = _ramFormats.FirstOrDefault(r => r.Format == _settings.RamDisplayFormat) ?? _ramFormats[0];

            // Rebuild language dropdown with native names + localized "Auto".
            var langList = new List<LanguageOption>(LocalizationService.AllLanguages.Count + 1)
            {
                new(LocalizationService.AutoCode, s.AutoLanguageLabel)
            };
            foreach (var lang in LocalizationService.AllLanguages)
                langList.Add(new(lang.Code, lang.NativeName));

            _languageOptions = [.. langList];
            LanguageCombo.ItemsSource = _languageOptions;
            string currentCode = LocalizationService.NormalizeCode(_settings.Language);
            LanguageCombo.SelectedItem = _languageOptions.FirstOrDefault(o => o.Code.Equals(currentCode, StringComparison.OrdinalIgnoreCase))
                                         ?? _languageOptions[0];

            // Refresh existing metric row labels/tooltips without losing order.
            foreach (var item in _metricItems)
                item.UpdateLocalization(GetMetricDisplayName(item.Kind), s.DragGripTooltip, s.ColorSwatchTooltip);

            UpdateOverlayToggleButton(_settings.OverlayVisible);
            UpdateMoveModeButton(_isMoveModeUnlocked);
            UpdateThemeToggleVisuals(ThemeService.IsDark);
            UpdateAppearanceControls();

            if (_lastPmSnapshot is not null && _lastHwSnapshot is not null)
                UpdateStatus(_lastPmSnapshot, _lastHwSnapshot);
            else
                StatusText.Text = s.StatusInitializing;
        }
        finally
        {
            _suppressEvents = wasSuppressed;
        }
    }

    private void BuildColorSwatches()
    {
        ColorSwatchesPanel.Children.Clear();
        _swatchBorders.Clear();

        foreach (string hex in PresetColors)
        {
            var color = OverlayWindow.ParseOverlayColor(hex);
            var border = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(color),
                BorderThickness = new Thickness(1.5),
                BorderBrush = (Brush)FindResource("SwatchIdleBorderBrush"),
                Margin = new Thickness(0, 0, 6, 0),
                Cursor = Cursors.Hand,
                Tag = hex,
                ToolTip = hex
            };
            border.MouseLeftButtonDown += ColorSwatch_Click;
            ColorSwatchesPanel.Children.Add(border);
            _swatchBorders.Add(border);
        }
    }

    private void LoadSettingsIntoControls()
    {
        _suppressEvents = true;
        try
        {
            var s = LocalizationService.Current;
            _metricItems.Clear();
            foreach (MetricKind kind in _settings.MetricOrder)
            {
                _metricItems.Add(new MetricItemVm(
                    kind,
                    GetMetricDisplayName(kind),
                    GetMetricShortLabel(kind),
                    _settings.IsMetricEnabled(kind),
                    _settings.GetMetricColor(kind),
                    s.DragGripTooltip,
                    s.ColorSwatchTooltip));
            }

            RamFormatCombo.SelectedItem = _ramFormats.FirstOrDefault(r => r.Format == _settings.RamDisplayFormat) ?? _ramFormats[0];

            int opacityPct = (int)Math.Round(Math.Clamp(_settings.OverlayBackgroundOpacity, 0.0, 1.0) * 100.0);
            OpacitySlider.Value = opacityPct;
            FontSizeSlider.Value = Math.Clamp(_settings.OverlayFontSize, 9.0, 26.0);
            TextShadowCheck.IsChecked = _settings.OverlayTextShadow;
            ShowBorderCheck.IsChecked = _settings.OverlayShowBorder;

            int clampedRefresh = Math.Clamp(_settings.RefreshIntervalMs, 100, 5000);
            RefreshSlider.Maximum = Math.Max(2000, clampedRefresh);
            RefreshSlider.Value = clampedRefresh;

            StartWithWindowsCheck.IsChecked = _settings.StartWithWindows;
            StartMinimizedCheck.IsChecked = _settings.StartMinimized;
            MinimizeToTrayOnCloseCheck.IsChecked = _settings.MinimizeToTrayOnClose;

            UpdateAppearanceControls();
            UpdateRefreshReadouts();
            UpdateOverlayToggleButton(_settings.OverlayVisible);
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private void UpdateAppearanceControls()
    {
        var s = LocalizationService.Current;
        int pct = (int)Math.Round(_settings.OverlayBackgroundOpacity * 100.0);
        OpacityValueText.Text = pct == 0 ? s.BgOpacityTransparentFormat : $"{pct}%";
        ShowBorderCheck.IsEnabled = pct > 0;

        string activeHex = _settings.OverlayBackgroundColor.Trim().ToUpperInvariant();
        var activeRing = (Brush)FindResource("AccentBrush");
        var defaultRing = (Brush)FindResource("SwatchIdleBorderBrush");

        foreach (var border in _swatchBorders)
        {
            string swatchHex = ((string)border.Tag).ToUpperInvariant();
            bool isActive = swatchHex == activeHex;
            border.BorderBrush = isActive ? activeRing : defaultRing;
            border.BorderThickness = new Thickness(isActive ? 2.5 : 1.5);
        }

        Color baseColor = OverlayWindow.ParseOverlayColor(_settings.OverlayBackgroundColor);
        if (pct <= 0)
        {
            PreviewOverlayBox.Background = Brushes.Transparent;
            PreviewOverlayBox.BorderBrush = Brushes.Transparent;
        }
        else
        {
            byte alpha = (byte)Math.Round(_settings.OverlayBackgroundOpacity * 255.0);
            PreviewOverlayBox.Background = new SolidColorBrush(Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B));
            PreviewOverlayBox.BorderBrush = _settings.OverlayShowBorder
                ? new SolidColorBrush(Color.FromArgb(0x50, 0xFF, 0xFF, 0xFF))
                : Brushes.Transparent;
        }

        PreviewTextPanel.Effect = _settings.OverlayTextShadow ? PreviewShadow : null;

        double fontSize = Math.Clamp(_settings.OverlayFontSize, 9.0, 26.0);
        FontSizeValueText.Text = $"{fontSize:0} px";
        double previewSize = Math.Clamp(fontSize, 9.0, 17.0);
        foreach (var child in PreviewTextPanel.Children)
        {
            if (child is TextBlock tb)
                tb.FontSize = previewSize;
        }

        PreviewFpsText.Foreground = CreateMetricBrush(_settings.GetMetricColor(MetricKind.Fps));
        PreviewGpuText.Foreground = CreateMetricBrush(_settings.GetMetricColor(MetricKind.GpuTemp));
        PreviewRamText.Foreground = CreateMetricBrush(_settings.GetMetricColor(MetricKind.RamUsage));

        var selectedRam = _ramFormats.FirstOrDefault(r => r.Format == _settings.RamDisplayFormat) ?? _ramFormats.FirstOrDefault();
        if (selectedRam is not null)
            PreviewRamText.Text = $"RAM {selectedRam.Sample}";

        UpdateActivePresetPills(OpacityPresetsPanel, pct);
        UpdateActivePresetPills(FontSizePresetsPanel, (int)Math.Round(fontSize));
    }

    private void UpdateRefreshReadouts()
    {
        string text = $"{_settings.RefreshIntervalMs} ms";
        RefreshValueText.Text = text;
        HeaderIntervalBadge.Text = text;
        UpdateActivePresetPills(RefreshPresetsPanel, _settings.RefreshIntervalMs);
    }

    private void UpdateActivePresetPills(Panel panel, int activeValue)
    {
        var activeBg = (Brush)FindResource("AccentSoftBrush");
        var activeBorder = (Brush)FindResource("AccentBorderBrush");
        var activeFg = (Brush)FindResource("AccentStrongBrush");

        foreach (var child in panel.Children)
        {
            if (child is Button { Tag: string tag } btn &&
                int.TryParse(tag, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            {
                if (val == activeValue)
                {
                    btn.Background = activeBg;
                    btn.BorderBrush = activeBorder;
                    btn.Foreground = activeFg;
                    btn.FontWeight = FontWeights.SemiBold;
                }
                else
                {
                    btn.ClearValue(BackgroundProperty);
                    btn.ClearValue(BorderBrushProperty);
                    btn.ClearValue(ForegroundProperty);
                    btn.ClearValue(FontWeightProperty);
                }
            }
        }
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents)
            return;

        if (LanguageCombo.SelectedItem is LanguageOption option)
        {
            _settings.Language = option.Code;
            LocalizationService.Apply(option.Code, notify: true);
            ApplyLocalization();
            _onSettingsChanged();
        }
    }

    private void MetricCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
            return;

        if (sender is CheckBox { DataContext: MetricItemVm item })
        {
            _settings.SetMetricEnabled(item.Kind, item.IsEnabled);
            _onSettingsChanged();
        }
    }

    private void MetricColorButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: MetricItemVm item })
            return;

        string defaultHex = AppSettings.DefaultMetricColors.TryGetValue(item.Kind, out string? def)
            ? def
            : "#F8FAFC";

        var picker = new ColorPickerWindow(
            owner: this,
            title: LocalizationService.Format(LocalizationService.Current.PickerMetricTitleFormat, item.DisplayName),
            initialHex: item.ColorHex,
            defaultHex: defaultHex,
            palette: ColorPickerWindow.MetricPalette,
            onPreviewColor: hex =>
            {
                item.ColorHex = hex;
                _settings.SetMetricColor(item.Kind, hex);
                UpdateAppearanceControls();
                _onLivePreview();
            });

        if (picker.ShowDialog() == true)
        {
            item.ColorHex = picker.SelectedHex;
            _settings.SetMetricColor(item.Kind, picker.SelectedHex);
            UpdateAppearanceControls();
            _onSettingsChanged();
        }
    }

    private void ResetMetricColorsButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.ResetMetricColors();
        foreach (var item in _metricItems)
            item.ColorHex = _settings.GetMetricColor(item.Kind);

        UpdateAppearanceControls();
        _onSettingsChanged();
    }

    private static SolidColorBrush CreateMetricBrush(string hex)
    {
        var brush = new SolidColorBrush(OverlayWindow.ParseOverlayColor(hex));
        brush.Freeze();
        return brush;
    }

    private static readonly SolidColorBrush DarkBadgeBgBrush = CreateFrozenColorBrush(0x18, 0x1C, 0x24);
    private static readonly SolidColorBrush LightBadgeBgBrush = CreateFrozenColorBrush(0xE5, 0xE7, 0xEB);

    private static SolidColorBrush CreateFrozenColorBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush CreateBadgeBackgroundBrush(string hex)
    {
        var c = OverlayWindow.ParseOverlayColor(hex);
        double luminance = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        return luminance < 0.22 ? LightBadgeBgBrush : DarkBadgeBgBrush;
    }

    private void RamFormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents)
            return;

        if (RamFormatCombo.SelectedItem is RamFormatOption option)
        {
            _settings.RamDisplayFormat = option.Format;
            UpdateAppearanceControls();
            _onSettingsChanged();
        }
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressEvents)
            return;

        _settings.OverlayBackgroundOpacity = Math.Clamp(e.NewValue / 100.0, 0.0, 1.0);
        UpdateAppearanceControls();
        _onSettingsChanged();
    }

    private void OpacityPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } &&
            int.TryParse(tag, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pct))
        {
            OpacitySlider.Value = pct;
        }
    }

    private void FontSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressEvents)
            return;

        _settings.OverlayFontSize = Math.Clamp(Math.Round(e.NewValue), 9.0, 26.0);
        UpdateAppearanceControls();
        _onSettingsChanged();
    }

    private void FontSizePreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } &&
            int.TryParse(tag, NumberStyles.Integer, CultureInfo.InvariantCulture, out int size))
        {
            FontSizeSlider.Value = size;
        }
    }

    private void ColorSwatch_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border { Tag: string hex })
        {
            _settings.OverlayBackgroundColor = hex;
            if (_settings.OverlayBackgroundOpacity < 0.05)
                OpacitySlider.Value = 55;
            else
            {
                UpdateAppearanceControls();
                _onSettingsChanged();
            }
        }
    }

    private void CustomColorButton_Click(object sender, RoutedEventArgs e)
    {
        double originalOpacity = _settings.OverlayBackgroundOpacity;
        bool autoBoosted = originalOpacity < 0.05;

        var picker = new ColorPickerWindow(
            owner: this,
            title: LocalizationService.Current.PickerBackgroundTitle,
            initialHex: _settings.OverlayBackgroundColor,
            defaultHex: "#0A0C10",
            palette: ColorPickerWindow.BackgroundPalette,
            onPreviewColor: hex =>
            {
                _settings.OverlayBackgroundColor = hex;
                if (autoBoosted)
                    _settings.OverlayBackgroundOpacity = 0.55;
                UpdateAppearanceControls();
                _onLivePreview();
            });

        if (picker.ShowDialog() == true)
        {
            _settings.OverlayBackgroundColor = picker.SelectedHex;
            if (autoBoosted)
            {
                _suppressEvents = true;
                _settings.OverlayBackgroundOpacity = 0.55;
                OpacitySlider.Value = 55;
                _suppressEvents = false;
            }
            UpdateAppearanceControls();
            _onSettingsChanged();
        }
        else if (autoBoosted)
        {
            _settings.OverlayBackgroundOpacity = originalOpacity;
            UpdateAppearanceControls();
            _onLivePreview();
        }
    }

    private void AppearanceToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
            return;

        _settings.OverlayTextShadow = TextShadowCheck.IsChecked == true;
        _settings.OverlayShowBorder = ShowBorderCheck.IsChecked == true;
        UpdateAppearanceControls();
        _onSettingsChanged();
    }

    private void RefreshSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressEvents)
            return;

        _settings.RefreshIntervalMs = Math.Clamp((int)Math.Round(e.NewValue), 100, 5000);
        UpdateRefreshReadouts();
        _onSettingsChanged();
    }

    private void RefreshPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } &&
            int.TryParse(tag, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ms))
        {
            RefreshSlider.Value = ms;
        }
    }

    #region Drag-and-Drop Reordering

    private void MetricRow_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsInsideInteractiveControl(e.OriginalSource as DependencyObject))
        {
            _draggedItem = null;
            return;
        }

        if (sender is Grid { DataContext: MetricItemVm item })
        {
            _dragStartPoint = e.GetPosition(this);
            _draggedItem = item;
        }
    }

    private void MetricRow_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging || _draggedItem is null || e.LeftButton != MouseButtonState.Pressed)
            return;

        Point current = e.GetPosition(this);
        Vector diff = _dragStartPoint - current;
        if (Math.Abs(diff.Y) < Math.Max(4, SystemParameters.MinimumVerticalDragDistance) &&
            Math.Abs(diff.X) < Math.Max(4, SystemParameters.MinimumHorizontalDragDistance))
        {
            return;
        }

        if (sender is Grid rowGrid)
        {
            _isDragging = true;
            SetRowOpacity(rowGrid, 0.45);
            try
            {
                var data = new DataObject(DragFormat, _draggedItem);
                DragDrop.DoDragDrop(rowGrid, data, DragDropEffects.Move);
            }
            finally
            {
                SetRowOpacity(rowGrid, 1.0);
                ClearAllDropIndicators();
                _draggedItem = null;
                _isDragging = false;
            }
        }
    }

    private void MetricRow_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging)
            _draggedItem = null;
    }

    private void MetricRow_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DragFormat) || sender is not Grid rowGrid)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;

        var dragged = e.Data.GetData(DragFormat) as MetricItemVm;
        if (ReferenceEquals(dragged, rowGrid.DataContext))
        {
            ClearDropIndicators(rowGrid);
            return;
        }

        bool insertBefore = e.GetPosition(rowGrid).Y < rowGrid.ActualHeight / 2.0;
        ShowDropIndicator(rowGrid, insertBefore);
    }

    private void MetricRow_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is Grid rowGrid)
            ClearDropIndicators(rowGrid);
    }

    private void MetricRow_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DragFormat) || sender is not Grid rowGrid)
            return;

        e.Handled = true;
        ClearAllDropIndicators();

        if (e.Data.GetData(DragFormat) is not MetricItemVm sourceItem ||
            rowGrid.DataContext is not MetricItemVm targetItem ||
            ReferenceEquals(sourceItem, targetItem))
        {
            return;
        }

        int oldIndex = _metricItems.IndexOf(sourceItem);
        int targetIndex = _metricItems.IndexOf(targetItem);
        if (oldIndex < 0 || targetIndex < 0)
            return;

        bool insertBefore = e.GetPosition(rowGrid).Y < rowGrid.ActualHeight / 2.0;
        int newIndex = insertBefore ? targetIndex : targetIndex + 1;
        if (oldIndex < newIndex)
            newIndex--;

        newIndex = Math.Clamp(newIndex, 0, _metricItems.Count - 1);
        if (oldIndex == newIndex)
            return;

        _metricItems.Move(oldIndex, newIndex);
        _settings.MetricOrder = _metricItems.Select(m => m.Kind).ToList();
        _onSettingsChanged();
    }

    private void MetricRow_GiveFeedback(object sender, GiveFeedbackEventArgs e)
    {
        Mouse.SetCursor(Cursors.SizeAll);
        e.UseDefaultCursors = false;
        e.Handled = true;
    }

    private static bool IsInsideInteractiveControl(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is CheckBox or ToggleButton or Button or ComboBox)
                return true;
            source = VisualTreeHelper.GetParent(source);
        }

        return false;
    }

    private static void SetRowOpacity(Grid rowGrid, double opacity)
    {
        if (FindChildByName<Border>(rowGrid, "RowSurface") is { } surface)
            surface.Opacity = opacity;
    }

    private void ShowDropIndicator(Grid rowGrid, bool top)
    {
        ClearAllDropIndicators();
        string name = top ? "DropLineTop" : "DropLineBottom";
        if (FindChildByName<Border>(rowGrid, name) is { } line)
            line.Visibility = Visibility.Visible;
    }

    private static void ClearDropIndicators(Grid rowGrid)
    {
        if (FindChildByName<Border>(rowGrid, "DropLineTop") is { } topLine)
            topLine.Visibility = Visibility.Collapsed;
        if (FindChildByName<Border>(rowGrid, "DropLineBottom") is { } bottomLine)
            bottomLine.Visibility = Visibility.Collapsed;
    }

    private void ClearAllDropIndicators()
    {
        for (int i = 0; i < MetricsList.Items.Count; i++)
        {
            if (MetricsList.ItemContainerGenerator.ContainerFromIndex(i) is ContentPresenter presenter &&
                VisualTreeHelper.GetChildrenCount(presenter) > 0 &&
                VisualTreeHelper.GetChild(presenter, 0) is Grid rowGrid)
            {
                ClearDropIndicators(rowGrid);
            }
        }
    }

    private static T? FindChildByName<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed && typed.Name == name)
                return typed;

            var nested = FindChildByName<T>(child, name);
            if (nested is not null)
                return nested;
        }

        return null;
    }

    #endregion

    private void StartWithWindowsCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
            return;

        bool enable = StartWithWindowsCheck.IsChecked == true;
        var (success, error) = StartupTaskService.Sync(enable, _settings.StartMinimized);

        if (!success)
        {
            _suppressEvents = true;
            StartWithWindowsCheck.IsChecked = !enable;
            _suppressEvents = false;

            MessageBox.Show(
                this,
                LocalizationService.Format(LocalizationService.Current.ErrorTaskSchedulerFormat, error ?? string.Empty),
                "MiniOSD",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _settings.StartWithWindows = enable;
        _onSettingsChanged();
    }

    private void StartMinimizedCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
            return;

        bool startMinimized = StartMinimizedCheck.IsChecked == true;
        _settings.StartMinimized = startMinimized;

        if (_settings.StartWithWindows)
        {
            var (success, error) = StartupTaskService.Sync(enable: true, startMinimized);
            if (!success)
            {
                MessageBox.Show(
                    this,
                    LocalizationService.Format(LocalizationService.Current.ErrorTaskSchedulerArgFormat, error ?? string.Empty),
                    "MiniOSD",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        _onSettingsChanged();
    }

    private void MinimizeToTrayCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
            return;

        _settings.MinimizeToTrayOnClose = MinimizeToTrayOnCloseCheck.IsChecked == true;
        _onSettingsChanged();
    }

    private void ToggleOverlayButton_Click(object sender, RoutedEventArgs e)
    {
        _onToggleOverlay();
    }

    private void ToggleMoveModeButton_Click(object sender, RoutedEventArgs e)
    {
        _onToggleMoveMode();
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        _onExitRequested();
    }

    private void PawnIoButton_Click(object sender, RoutedEventArgs e)
    {
        const string url = "https://pawnio.eu/";
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            MessageBox.Show(
                this,
                LocalizationService.Format(LocalizationService.Current.ErrorOpenBrowserFormat, url),
                "MiniOSD",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private static bool IsPawnIoInstalled()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO");
            if (key is not null)
                return true;

            string dllPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PawnIO", "PawnIOLib.dll");
            return File.Exists(dllPath);
        }
        catch
        {
            return false;
        }
    }

    private static string GetMetricDisplayName(MetricKind kind)
    {
        var s = LocalizationService.Current;
        return kind switch
        {
            MetricKind.Fps => s.MetricFps,
            MetricKind.GpuUsage => s.MetricGpuUsage,
            MetricKind.GpuTemp => s.MetricGpuTemp,
            MetricKind.GpuHotspot => s.MetricGpuHotspot,
            MetricKind.CpuUsage => s.MetricCpuUsage,
            MetricKind.CpuTemp => s.MetricCpuTemp,
            MetricKind.RamUsage => s.MetricRamUsage,
            _ => kind.ToString()
        };
    }

    private static string GetMetricShortLabel(MetricKind kind) => kind switch
    {
        MetricKind.Fps => "FPS",
        MetricKind.GpuUsage => "GPU",
        MetricKind.GpuTemp => "GPU T",
        MetricKind.GpuHotspot => "Hot",
        MetricKind.CpuUsage => "CPU",
        MetricKind.CpuTemp => "CPU T",
        MetricKind.RamUsage => "RAM",
        _ => "?"
    };

    private static DropShadowEffect CreatePreviewShadow()
    {
        var effect = new DropShadowEffect
        {
            Color = Colors.Black,
            BlurRadius = 3.5,
            ShadowDepth = 0,
            Opacity = 0.95
        };
        effect.Freeze();
        return effect;
    }

    private sealed record RamFormatOption(RamDisplayFormat Format, string Label, string Sample)
    {
        public override string ToString() => Label;
    }

    private sealed record LanguageOption(string Code, string DisplayName)
    {
        public override string ToString() => DisplayName;
    }

    public sealed class MetricItemVm : INotifyPropertyChanged
    {
        private bool _isEnabled;
        private string _displayName;
        private string _dragTooltip;
        private string _colorTooltip;
        private string _colorHex;
        private SolidColorBrush _colorBrush;
        private SolidColorBrush _badgeBackgroundBrush;

        public MetricItemVm(
            MetricKind kind,
            string displayName,
            string shortLabel,
            bool isEnabled,
            string colorHex,
            string dragTooltip,
            string colorTooltip)
        {
            Kind = kind;
            _displayName = displayName;
            ShortLabel = shortLabel;
            _isEnabled = isEnabled;
            _colorHex = colorHex;
            _colorBrush = CreateMetricBrush(colorHex);
            _badgeBackgroundBrush = CreateBadgeBackgroundBrush(colorHex);
            _dragTooltip = dragTooltip;
            _colorTooltip = colorTooltip;
        }

        public MetricKind Kind { get; }
        public string ShortLabel { get; }

        public string DisplayName
        {
            get => _displayName;
            private set
            {
                if (_displayName == value) return;
                _displayName = value;
                OnPropertyChanged();
            }
        }

        public string DragTooltip
        {
            get => _dragTooltip;
            private set
            {
                if (_dragTooltip == value) return;
                _dragTooltip = value;
                OnPropertyChanged();
            }
        }

        public string ColorTooltip
        {
            get => _colorTooltip;
            private set
            {
                if (_colorTooltip == value) return;
                _colorTooltip = value;
                OnPropertyChanged();
            }
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled == value) return;
                _isEnabled = value;
                OnPropertyChanged();
            }
        }

        public string ColorHex
        {
            get => _colorHex;
            set
            {
                if (string.Equals(_colorHex, value, StringComparison.OrdinalIgnoreCase)) return;
                _colorHex = value;
                _colorBrush = CreateMetricBrush(value);
                _badgeBackgroundBrush = CreateBadgeBackgroundBrush(value);
                OnPropertyChanged();
                OnPropertyChanged(nameof(ColorBrush));
                OnPropertyChanged(nameof(BadgeBackgroundBrush));
            }
        }

        public SolidColorBrush ColorBrush => _colorBrush;
        public SolidColorBrush BadgeBackgroundBrush => _badgeBackgroundBrush;

        public void UpdateLocalization(string displayName, string dragTooltip, string colorTooltip)
        {
            DisplayName = displayName;
            DragTooltip = dragTooltip;
            ColorTooltip = colorTooltip;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
