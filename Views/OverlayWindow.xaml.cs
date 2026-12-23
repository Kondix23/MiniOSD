using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using MiniOSD.Interop;
using MiniOSD.Models;

namespace MiniOSD.Views;

public partial class OverlayWindow : Window
{
    private static readonly FontFamily OverlayFont = new("Cascadia Mono, Consolas, Lucida Console, Courier New");
    private static readonly SolidColorBrush MutedBrush = CreateFrozenBrush(0xA3, 0xAE, 0xBF);
    private static readonly SolidColorBrush WarningBrush = CreateFrozenBrush(0xFB, 0xBF, 0x24);
    private static readonly SolidColorBrush DangerBrush = CreateFrozenBrush(0xF8, 0x71, 0x71);
    private static readonly SolidColorBrush SubtleBorderBrush = CreateFrozenBrush(0x48, 0xFF, 0xFF, 0xFF);
    private static readonly SolidColorBrush MoveModeBorderBrush = CreateFrozenBrush(0xFF, 0x38, 0xBD, 0xF8);
    private static readonly SolidColorBrush MoveModeMinBgBrush = CreateFrozenBrush(0x55, 0x0C, 0x1E, 0x30);
    private static readonly DropShadowEffect SharedShadow = CreateFrozenShadow();

    private readonly Dictionary<MetricKind, (TextBlock Label, TextBlock Value)> _rows = new();
    private readonly Dictionary<string, SolidColorBrush> _colorBrushCache = new(StringComparer.OrdinalIgnoreCase);
    private IntPtr _hwnd;
    private HwndSource? _hwndSource;
    private HardwareSnapshot? _lastHardwareSnapshot;
    private PresentMonSnapshot? _lastPresentMonSnapshot;
    private AppSettings? _currentSettings;
    private bool _isMoveMode;

    public event Action<double, double>? PositionCommitted;
    public event Action? LockRequested;
    public event Action? ShutdownRequested;

    public bool IsMoveMode => _isMoveMode;

    public OverlayWindow()
    {
        InitializeComponent();
        BuildMetricRows();
        PreviewKeyDown += OverlayWindow_PreviewKeyDown;
    }

    internal static Color ParseOverlayColor(string? hex)
    {
        if (!string.IsNullOrWhiteSpace(hex))
        {
            try
            {
                if (ColorConverter.ConvertFromString(hex.Trim()) is Color color)
                    return Color.FromRgb(color.R, color.G, color.B);
            }
            catch
            {
                // Fallback below.
            }
        }

        return Color.FromRgb(0x0A, 0x0C, 0x10);
    }

    internal static string FormatRam(HardwareSnapshot hw, RamDisplayFormat format)
    {
        if (!hw.RamUsedGb.HasValue || !hw.RamTotalGb.HasValue || !hw.RamUsagePercent.HasValue)
            return "N/A";

        double used = hw.RamUsedGb.Value;
        double total = hw.RamTotalGb.Value;
        double pct = Math.Round(hw.RamUsagePercent.Value);

        return format switch
        {
            RamDisplayFormat.Percent => string.Format(CultureInfo.InvariantCulture, "{0:0}%", pct),
            RamDisplayFormat.UsedGbAndPercent => string.Format(CultureInfo.InvariantCulture, "{0:0.0} GB {1:0}%", used, pct),
            RamDisplayFormat.UsedOfTotal => string.Format(CultureInfo.InvariantCulture, "{0:0.0}/{1:0.0} GB", used, total),
            RamDisplayFormat.UsedOfTotalAndPercent => string.Format(CultureInfo.InvariantCulture, "{0:0.0}/{1:0.0} GB ({2:0}%)", used, total, pct),
            _ => string.Format(CultureInfo.InvariantCulture, "{0:0.0} GB", used)
        };
    }

    public void ApplyPosition(double left, double top)
    {
        double minLeft = SystemParameters.VirtualScreenLeft;
        double minTop = SystemParameters.VirtualScreenTop;
        double maxLeft = minLeft + Math.Max(0, SystemParameters.VirtualScreenWidth - 90);
        double maxTop = minTop + Math.Max(0, SystemParameters.VirtualScreenHeight - 40);

        Left = Math.Clamp(left, minLeft, maxLeft);
        Top = Math.Clamp(top, minTop, maxTop);
    }

    public void SetMoveMode(bool unlocked)
    {
        _isMoveMode = unlocked;
        IsHitTestVisible = unlocked;
        Focusable = unlocked;
        Cursor = unlocked ? Cursors.SizeAll : Cursors.Arrow;
        RootBorder.Cursor = unlocked ? Cursors.SizeAll : Cursors.Arrow;
        RootBorder.ToolTip = unlocked ? Services.LocalizationService.Current.OverlayMoveTooltip : null;

        if (_hwnd != IntPtr.Zero)
            NativeMethods.SetOverlayClickThrough(_hwnd, clickThrough: !unlocked);

        if (unlocked)
            Activate();

        if (_currentSettings is not null)
            ApplyAppearanceAndLayout(_currentSettings);
    }

    public void ApplyAppearanceAndLayout(AppSettings settings)
    {
        _currentSettings = settings;

        double opacity = Math.Clamp(settings.OverlayBackgroundOpacity, 0.0, 1.0);
        Color baseColor = ParseOverlayColor(settings.OverlayBackgroundColor);

        // Keep Padding and BorderThickness CONSTANT regardless of opacity/border toggle
        // so the text never jumps by a few pixels when switching between 0% and 5%.
        if (_isMoveMode)
        {
            if (opacity < 0.25)
            {
                RootBorder.Background = MoveModeMinBgBrush;
            }
            else
            {
                byte alpha = (byte)Math.Round(opacity * 255.0);
                RootBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B));
            }
            RootBorder.BorderBrush = MoveModeBorderBrush;
        }
        else
        {
            if (opacity <= 0.005)
            {
                RootBorder.Background = Brushes.Transparent;
            }
            else
            {
                byte alpha = (byte)Math.Round(opacity * 255.0);
                RootBorder.Background = new SolidColorBrush(Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B));
            }

            bool showBorder = settings.OverlayShowBorder && opacity > 0.005;
            RootBorder.BorderBrush = showBorder ? SubtleBorderBrush : Brushes.Transparent;
        }

        MetricsGrid.Effect = settings.OverlayTextShadow ? SharedShadow : null;

        double fontSize = Math.Clamp(settings.OverlayFontSize, 9.0, 26.0);
        double columnGap = Math.Max(7.0, Math.Round(fontSize * 0.72));

        int rowIndex = 0;
        bool anyVisible = false;
        foreach (MetricKind kind in settings.MetricOrder)
        {
            if (!_rows.TryGetValue(kind, out var pair))
                continue;

            bool isVisible = settings.IsMetricEnabled(kind);
            var visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
            pair.Label.Visibility = visibility;
            pair.Value.Visibility = visibility;

            var metricBrush = GetMetricBrush(settings, kind);
            pair.Label.Foreground = metricBrush;
            pair.Label.FontSize = fontSize;
            pair.Value.FontSize = fontSize;
            pair.Label.Margin = new Thickness(0, 0.5, columnGap, 0.5);

            Grid.SetRow(pair.Label, rowIndex);
            Grid.SetRow(pair.Value, rowIndex);
            rowIndex++;

            if (isVisible)
                anyVisible = true;
        }

        RootBorder.Visibility = anyVisible ? Visibility.Visible : Visibility.Collapsed;

        // Immediately reflect format changes (e.g. RAM format) without waiting for next timer tick.
        if (_lastHardwareSnapshot is not null && _lastPresentMonSnapshot is not null)
            RenderValues(settings, _lastHardwareSnapshot, _lastPresentMonSnapshot);
    }

    public void UpdateMetrics(AppSettings settings, HardwareSnapshot hw, PresentMonSnapshot pm)
    {
        _lastHardwareSnapshot = hw;
        _lastPresentMonSnapshot = pm;

        ApplyAppearanceAndLayout(settings);

        if (IsVisible && _hwnd != IntPtr.Zero && !_isMoveMode)
            NativeMethods.EnsureTopmost(_hwnd);
    }

    private void RootBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_isMoveMode)
            return;

        try
        {
            DragMove();
            ApplyPosition(Left, Top);
            PositionCommitted?.Invoke(Left, Top);
        }
        catch
        {
            // DragMove can throw if mouse button was released prematurely.
        }
    }

    private void RootBorder_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isMoveMode)
            return;

        e.Handled = true;
        LockRequested?.Invoke();
    }

    private void OverlayWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_isMoveMode && e.Key is Key.Escape or Key.Enter)
        {
            e.Handled = true;
            LockRequested?.Invoke();
        }
    }

    private void RenderValues(AppSettings settings, HardwareSnapshot hw, PresentMonSnapshot pm)
    {
        if (settings.ShowFps)
        {
            var fpsValue = _rows[MetricKind.Fps].Value;
            switch (pm.Status)
            {
                case PresentMonStatus.MissingExecutable:
                    fpsValue.Text = Services.LocalizationService.Current.OverlayMissingPmShort;
                    fpsValue.Foreground = WarningBrush;
                    break;

                case PresentMonStatus.Error:
                    fpsValue.Text = Services.LocalizationService.Current.OverlayErrorPmShort;
                    fpsValue.Foreground = DangerBrush;
                    break;

                case PresentMonStatus.Starting:
                    fpsValue.Text = "...";
                    fpsValue.Foreground = MutedBrush;
                    break;

                case PresentMonStatus.Running when pm.Fps.HasValue:
                    fpsValue.Text = Math.Round(pm.Fps.Value).ToString(CultureInfo.InvariantCulture);
                    fpsValue.Foreground = GetMetricBrush(settings, MetricKind.Fps);
                    break;

                default:
                    fpsValue.Text = "--";
                    fpsValue.Foreground = MutedBrush;
                    break;
            }
        }

        if (settings.ShowGpuUsage)
            SetPercentText(_rows[MetricKind.GpuUsage].Value, hw.GpuUsagePercent, GetMetricBrush(settings, MetricKind.GpuUsage));

        if (settings.ShowGpuTemp)
            SetTempText(_rows[MetricKind.GpuTemp].Value, hw.GpuTempC, GetMetricBrush(settings, MetricKind.GpuTemp));

        if (settings.ShowGpuHotspot)
            SetTempText(_rows[MetricKind.GpuHotspot].Value, hw.GpuHotspotC, GetMetricBrush(settings, MetricKind.GpuHotspot), hotspotMode: true);

        if (settings.ShowCpuUsage)
            SetPercentText(_rows[MetricKind.CpuUsage].Value, hw.CpuUsagePercent, GetMetricBrush(settings, MetricKind.CpuUsage));

        if (settings.ShowCpuTemp)
            SetTempText(_rows[MetricKind.CpuTemp].Value, hw.CpuTempC, GetMetricBrush(settings, MetricKind.CpuTemp));

        if (settings.ShowRamUsage)
        {
            var ramValue = _rows[MetricKind.RamUsage].Value;
            ramValue.Text = FormatRam(hw, settings.RamDisplayFormat);
            if (hw.RamUsagePercent.HasValue)
            {
                ramValue.Foreground = hw.RamUsagePercent.Value >= 90
                    ? DangerBrush
                    : GetMetricBrush(settings, MetricKind.RamUsage);
            }
            else
            {
                ramValue.Foreground = MutedBrush;
            }
        }
    }

    private SolidColorBrush GetMetricBrush(AppSettings settings, MetricKind kind)
    {
        string hex = settings.GetMetricColor(kind).Trim().ToUpperInvariant();
        if (_colorBrushCache.TryGetValue(hex, out var cached))
            return cached;

        var color = ParseOverlayColor(hex);
        var brush = CreateFrozenBrush(color.R, color.G, color.B);
        _colorBrushCache[hex] = brush;
        return brush;
    }

    private void BuildMetricRows()
    {
        AddRow(MetricKind.Fps, "FPS", "--", AppSettings.DefaultMetricColors[MetricKind.Fps]);
        AddRow(MetricKind.GpuUsage, "GPU", "N/A", AppSettings.DefaultMetricColors[MetricKind.GpuUsage]);
        AddRow(MetricKind.GpuTemp, "GPU T", "N/A", AppSettings.DefaultMetricColors[MetricKind.GpuTemp]);
        AddRow(MetricKind.GpuHotspot, "Hot", "N/A", AppSettings.DefaultMetricColors[MetricKind.GpuHotspot]);
        AddRow(MetricKind.CpuUsage, "CPU", "N/A", AppSettings.DefaultMetricColors[MetricKind.CpuUsage]);
        AddRow(MetricKind.CpuTemp, "CPU T", "N/A", AppSettings.DefaultMetricColors[MetricKind.CpuTemp]);
        AddRow(MetricKind.RamUsage, "RAM", "N/A", AppSettings.DefaultMetricColors[MetricKind.RamUsage]);
    }

    private void AddRow(MetricKind kind, string labelText, string initialValue, string initialHex)
    {
        var color = ParseOverlayColor(initialHex);
        var initialBrush = CreateFrozenBrush(color.R, color.G, color.B);

        var label = new TextBlock
        {
            Text = labelText,
            FontFamily = OverlayFont,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = initialBrush,
            Margin = new Thickness(0, 0.5, 9, 0.5),
            VerticalAlignment = VerticalAlignment.Center
        };

        var value = new TextBlock
        {
            Text = initialValue,
            FontFamily = OverlayFont,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = initialBrush,
            Margin = new Thickness(0, 0.5, 0, 0.5),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };

        Grid.SetColumn(label, 0);
        Grid.SetColumn(value, 1);

        MetricsGrid.Children.Add(label);
        MetricsGrid.Children.Add(value);

        _rows[kind] = (label, value);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.SetOverlayClickThrough(_hwnd, clickThrough: !_isMoveMode);

        _hwndSource = HwndSource.FromHwnd(_hwnd);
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
            handled = true;
            ShutdownRequested?.Invoke();
            return IntPtr.Zero;
        }

        if (!_isMoveMode && msg == NativeMethods.WM_MOUSEACTIVATE)
        {
            handled = true;
            return new IntPtr(NativeMethods.MA_NOACTIVATE);
        }

        return IntPtr.Zero;
    }

    private static void SetPercentText(TextBlock block, float? value, Brush normalBrush)
    {
        if (value.HasValue && float.IsFinite(value.Value))
        {
            float clamped = Math.Clamp(value.Value, 0f, 100f);
            block.Text = $"{Math.Round(clamped):0}%";
            block.Foreground = clamped >= 95f ? WarningBrush : normalBrush;
        }
        else
        {
            block.Text = "N/A";
            block.Foreground = MutedBrush;
        }
    }

    private static void SetTempText(TextBlock block, float? value, Brush normalBrush, bool hotspotMode = false)
    {
        if (value.HasValue && float.IsFinite(value.Value) && value.Value > 0f)
        {
            float temp = value.Value;
            block.Text = $"{Math.Round(temp):0}°C";

            float dangerThreshold = hotspotMode ? 100f : 90f;
            block.Foreground = temp >= dangerThreshold ? DangerBrush : normalBrush;
        }
        else
        {
            block.Text = "N/A";
            block.Foreground = MutedBrush;
        }
    }

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b) =>
        CreateFrozenBrush(0xFF, r, g, b);

    private static SolidColorBrush CreateFrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static DropShadowEffect CreateFrozenShadow()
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
}
