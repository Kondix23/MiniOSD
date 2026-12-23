using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MiniOSD.Interop;

namespace MiniOSD.Views;

public partial class ColorPickerWindow : Window
{
    public static readonly string[] MetricPalette =
    [
        "#4ADE80", "#22C55E", "#A3E635", "#FACC15", "#FBBF24", "#FB923C", "#FB7185", "#F87171",
        "#38BDF8", "#22D3EE", "#2DD4BF", "#60A5FA", "#818CF8", "#C084FC", "#F472B6", "#F8FAFC"
    ];

    public static readonly string[] BackgroundPalette =
    [
        "#0A0C10", "#14171D", "#1E2430", "#2D3748", "#0F172A", "#1E1233", "#0C221B", "#2A1116",
        "#000000", "#18181B", "#1C1917", "#172554", "#311042", "#042F2E", "#3F1219", "#FFFFFF"
    ];

    private readonly string _originalHex;
    private readonly string? _defaultHex;
    private readonly Action<string> _onPreviewColor;
    private readonly List<Border> _swatchBorders = [];

    private double _hue;
    private double _sat;
    private double _val;
    private bool _suppressHexEvent;
    private bool _draggingSv;
    private bool _draggingHue;
    private bool _committed;
    private bool _userMoved;
    private bool _closed;

    public string SelectedHex { get; private set; }

    public ColorPickerWindow(
        Window owner,
        string title,
        string initialHex,
        string? defaultHex,
        string[] palette,
        Action<string> onPreviewColor)
    {
        Owner = owner;
        _originalHex = NormalizeHex(initialHex);
        _defaultHex = string.IsNullOrWhiteSpace(defaultHex) ? null : NormalizeHex(defaultHex);
        _onPreviewColor = onPreviewColor;
        SelectedHex = _originalHex;

        InitializeComponent();

        var s = Services.LocalizationService.Current;
        Title = s.PickerWindowTitle;
        TitleText.Text = title;
        SubtitleText.Text = s.PickerSubtitle;
        CloseIconButton.ToolTip = s.PickerCloseTooltip;
        OriginalColorChip.ToolTip = s.PickerPrevColorTooltip;
        NewColorChip.ToolTip = s.PickerNewColorTooltip;
        DefaultButton.Content = s.PickerButtonDefault;
        CancelButton.Content = s.PickerButtonCancel;
        DoneButton.Content = s.PickerButtonDone;
        DefaultButton.Visibility = _defaultHex is null ? Visibility.Collapsed : Visibility.Visible;

        Color initial = OverlayWindow.ParseOverlayColor(_originalHex);
        OriginalColorChip.Background = new SolidColorBrush(initial);

        BuildSwatches(palette);
        SetColorFromRgb(initial, raisePreview: false, updateHexBox: true);

        Loaded += (_, _) =>
        {
            PositionNearOwner(owner, useNativePickerSize: false);
            UpdateVisualThumbs();
        };
        DpiChanged += (_, _) =>
        {
            if (_userMoved || _closed)
                return;

            Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Loaded,
                () =>
                {
                    if (!_userMoved && !_closed && IsLoaded && owner.IsLoaded)
                        PositionNearOwner(owner, useNativePickerSize: true);
                });
        };
        PreviewKeyDown += ColorPickerWindow_PreviewKeyDown;
    }

    private void PositionNearOwner(Window owner, bool useNativePickerSize)
    {
        double pickerDipW = ActualWidth > 0 ? ActualWidth : (double.IsFinite(Width) ? Width : 0);
        double pickerDipH = ActualHeight > 0 ? ActualHeight : (double.IsFinite(Height) ? Height : 0);

        IntPtr ownerHwnd = new WindowInteropHelper(owner).Handle;
        IntPtr pickerHwnd = new WindowInteropHelper(this).Handle;

        if (ownerHwnd != IntPtr.Zero &&
            pickerHwnd != IntPtr.Zero &&
            NativeMethods.GetWindowRect(ownerHwnd, out var ownerRect))
        {
            var workArea = System.Windows.Forms.Screen.FromHandle(ownerHwnd).WorkingArea;
            var dpi = VisualTreeHelper.GetDpi(owner);
            double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
            double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

            bool hasPickerRect = NativeMethods.GetWindowRect(pickerHwnd, out var pickerRect);
            int pickerWidth;
            int pickerHeight;
            if (useNativePickerSize && hasPickerRect)
            {
                pickerWidth = Math.Max(0, pickerRect.Right - pickerRect.Left);
                pickerHeight = Math.Max(0, pickerRect.Bottom - pickerRect.Top);
            }
            else
            {
                pickerWidth = (int)Math.Round(pickerDipW * scaleX);
                pickerHeight = (int)Math.Round(pickerDipH * scaleY);
            }

            int overlapX = (int)Math.Round(8.0 * scaleX);
            int offsetY = (int)Math.Round(120.0 * scaleY);

            var (physLeft, physTop) = ComputePopupPosition(
                ownerRect.Left, ownerRect.Top, ownerRect.Right,
                workArea.Left, workArea.Top, workArea.Right, workArea.Bottom,
                pickerWidth, pickerHeight, overlapX, offsetY);

            int targetX = (int)Math.Round(physLeft);
            int targetY = (int)Math.Round(physTop);
            if (hasPickerRect && pickerRect.Left == targetX && pickerRect.Top == targetY)
                return;

            if (NativeMethods.SetWindowPos(
                    pickerHwnd,
                    IntPtr.Zero,
                    targetX,
                    targetY,
                    0,
                    0,
                    NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE))
            {
                return;
            }
        }

        // Fallback when native handles are unavailable or SetWindowPos fails.
        var fallbackArea = SystemParameters.WorkArea;
        double ownerWidth = owner.ActualWidth > 0
            ? owner.ActualWidth
            : (double.IsFinite(owner.Width) ? owner.Width : 0);
        double ownerLeft = double.IsFinite(owner.Left) ? owner.Left : fallbackArea.Left;
        double ownerTop = double.IsFinite(owner.Top) ? owner.Top : fallbackArea.Top;
        var (left, top) = ComputePopupPosition(
            ownerLeft, ownerTop, ownerLeft + ownerWidth,
            fallbackArea.Left, fallbackArea.Top, fallbackArea.Right, fallbackArea.Bottom,
            pickerDipW, pickerDipH, 8.0, 120.0);

        Left = left;
        Top = top;
    }

    internal static (double Left, double Top) ComputePopupPosition(
        double ownerLeft, double ownerTop, double ownerRight,
        double workLeft, double workTop, double workRight, double workBottom,
        double pickerWidth, double pickerHeight,
        double overlapX, double offsetY)
    {
        if (!double.IsFinite(workLeft) || !double.IsFinite(workTop) ||
            !double.IsFinite(workRight) || !double.IsFinite(workBottom))
        {
            return (0.0, 0.0);
        }

        double maxWorkW = Math.Max(0.0, workRight - workLeft);
        double maxWorkH = Math.Max(0.0, workBottom - workTop);
        pickerWidth = double.IsFinite(pickerWidth) ? Math.Max(0.0, pickerWidth) : 0.0;
        pickerHeight = double.IsFinite(pickerHeight) ? Math.Max(0.0, pickerHeight) : 0.0;
        overlapX = double.IsFinite(overlapX) ? overlapX : 0.0;
        offsetY = double.IsFinite(offsetY) ? offsetY : 0.0;

        double safeOwnerLeft = double.IsFinite(ownerLeft) ? ownerLeft : workLeft;
        double safeOwnerTop = double.IsFinite(ownerTop) ? ownerTop : workTop;
        double safeOwnerRight = double.IsFinite(ownerRight) ? ownerRight : safeOwnerLeft;

        double desiredLeft = safeOwnerRight - overlapX;
        double desiredTop = safeOwnerTop + offsetY;

        if (desiredLeft + pickerWidth > workRight)
            desiredLeft = safeOwnerLeft - pickerWidth + overlapX;

        if (desiredLeft < workLeft)
            desiredLeft = workLeft + (maxWorkW - pickerWidth) / 2.0;

        double maxLeft = Math.Max(workLeft, workRight - pickerWidth);
        double maxTop = Math.Max(workTop, workBottom - pickerHeight);
        return (Math.Clamp(desiredLeft, workLeft, maxLeft), Math.Clamp(desiredTop, workTop, maxTop));
    }

    private void BuildSwatches(string[] palette)
    {
        SwatchesGrid.Children.Clear();
        _swatchBorders.Clear();

        foreach (string hex in palette)
        {
            string normalized = NormalizeHex(hex);
            var color = OverlayWindow.ParseOverlayColor(normalized);

            var border = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(11),
                Margin = new Thickness(0, 3, 0, 3),
                Background = new SolidColorBrush(color),
                BorderThickness = new Thickness(1.5),
                BorderBrush = (Brush)FindResource("SwatchIdleBorderBrush"),
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Center,
                Tag = normalized,
                ToolTip = normalized
            };
            border.MouseLeftButtonDown += Swatch_MouseLeftButtonDown;
            SwatchesGrid.Children.Add(border);
            _swatchBorders.Add(border);
        }
    }

    private void Swatch_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border { Tag: string hex })
        {
            var color = OverlayWindow.ParseOverlayColor(hex);
            SetColorFromRgb(color, raisePreview: true, updateHexBox: true);
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            _userMoved = true;
            DragMove();
        }
    }

    private void SvSurface_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        double w = SvGradientLayer.ActualWidth;
        double h = SvGradientLayer.ActualHeight;
        if (w > 0 && h > 0)
        {
            var clip = new RectangleGeometry(new Rect(0, 0, w, h), 11, 11);
            clip.Freeze();
            SvGradientLayer.Clip = clip;
        }
        UpdateVisualThumbs();
    }

    private void SvSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _draggingSv = true;
        SvSurface.CaptureMouse();
        UpdateSvFromPoint(e.GetPosition(SvSurface));
    }

    private void SvSurface_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggingSv)
            UpdateSvFromPoint(e.GetPosition(SvSurface));
    }

    private void SvSurface_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_draggingSv)
            return;
        _draggingSv = false;
        SvSurface.ReleaseMouseCapture();
    }

    private void UpdateSvFromPoint(Point pt)
    {
        double w = SvSurface.ActualWidth;
        double h = SvSurface.ActualHeight;
        if (w <= 0 || h <= 0)
            return;

        _sat = Math.Clamp(pt.X / w, 0.0, 1.0);
        _val = Math.Clamp(1.0 - (pt.Y / h), 0.0, 1.0);
        ApplyHsv(raisePreview: true, updateHexBox: true);
    }

    private void HueSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _draggingHue = true;
        HueSurface.CaptureMouse();
        UpdateHueFromPoint(e.GetPosition(HueSurface));
    }

    private void HueSurface_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggingHue)
            UpdateHueFromPoint(e.GetPosition(HueSurface));
    }

    private void HueSurface_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_draggingHue)
            return;
        _draggingHue = false;
        HueSurface.ReleaseMouseCapture();
    }

    private void UpdateHueFromPoint(Point pt)
    {
        double w = HueSurface.ActualWidth;
        if (w <= 0)
            return;

        _hue = Math.Clamp(pt.X / w, 0.0, 1.0) * 359.999;
        ApplyHsv(raisePreview: true, updateHexBox: true);
    }

    private void HexTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressHexEvent)
            return;

        string raw = HexTextBox.Text.Trim();
        if (!raw.StartsWith('#'))
            raw = "#" + raw;

        if (raw.Length == 7 && IsValidHex(raw))
        {
            var color = OverlayWindow.ParseOverlayColor(raw);
            SetColorFromRgb(color, raisePreview: true, updateHexBox: false);
        }
    }

    private void DefaultButton_Click(object sender, RoutedEventArgs e)
    {
        if (_defaultHex is null)
            return;

        var color = OverlayWindow.ParseOverlayColor(_defaultHex);
        SetColorFromRgb(color, raisePreview: true, updateHexBox: true);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        RevertAndClose();
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        _committed = true;
        DialogResult = true;
        Close();
    }

    private void ColorPickerWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            RevertAndClose();
        }
        else if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _committed = true;
            DialogResult = true;
            Close();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        if (!_committed)
            _onPreviewColor(_originalHex);

        base.OnClosed(e);
    }

    private void RevertAndClose()
    {
        _committed = false;
        SelectedHex = _originalHex;
        _onPreviewColor(_originalHex);
        DialogResult = false;
        Close();
    }

    private void SetColorFromRgb(Color color, bool raisePreview, bool updateHexBox)
    {
        (_hue, _sat, _val) = RgbToHsv(color);
        ApplyHsv(raisePreview, updateHexBox);
    }

    private void ApplyHsv(bool raisePreview, bool updateHexBox)
    {
        Color pureHue = HsvToColor(_hue, 1.0, 1.0);
        Color current = HsvToColor(_hue, _sat, _val);
        string hex = $"#{current.R:X2}{current.G:X2}{current.B:X2}";
        SelectedHex = hex;

        SvGradientLayer.Background = new SolidColorBrush(pureHue);
        HueThumb.Background = new SolidColorBrush(pureHue);
        NewColorChip.Background = new SolidColorBrush(current);

        if (updateHexBox)
        {
            _suppressHexEvent = true;
            HexTextBox.Text = hex;
            HexTextBox.CaretIndex = hex.Length;
            _suppressHexEvent = false;
        }

        UpdateSwatchSelection(hex);
        UpdateVisualThumbs();

        if (raisePreview)
            _onPreviewColor(hex);
    }

    private void UpdateVisualThumbs()
    {
        double svW = SvSurface.ActualWidth;
        double svH = SvSurface.ActualHeight;
        if (svW > 0 && svH > 0)
        {
            Canvas.SetLeft(SvThumb, (_sat * svW) - (SvThumb.Width / 2.0));
            Canvas.SetTop(SvThumb, ((1.0 - _val) * svH) - (SvThumb.Height / 2.0));
        }

        double hueW = HueSurface.ActualWidth;
        if (hueW > 0)
        {
            double x = ((_hue / 359.999) * hueW) - (HueThumb.Width / 2.0);
            Canvas.SetLeft(HueThumb, Math.Clamp(x, -1.0, hueW - HueThumb.Width + 1.0));
        }
    }

    private void UpdateSwatchSelection(string activeHex)
    {
        var activeBorder = (Brush)FindResource("AccentBrush");
        var idleBorder = (Brush)FindResource("SwatchIdleBorderBrush");

        foreach (var border in _swatchBorders)
        {
            string tag = (string)border.Tag;
            bool isActive = string.Equals(tag, activeHex, StringComparison.OrdinalIgnoreCase);
            border.BorderBrush = isActive ? activeBorder : idleBorder;
            border.BorderThickness = new Thickness(isActive ? 2.5 : 1.5);
        }
    }

    private static string NormalizeHex(string hex)
    {
        var c = OverlayWindow.ParseOverlayColor(hex);
        return $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    }

    private static bool IsValidHex(string value)
    {
        if (value.Length != 7 || value[0] != '#')
            return false;

        for (int i = 1; i < 7; i++)
        {
            char ch = value[i];
            bool isHex = (ch >= '0' && ch <= '9') ||
                         (ch >= 'a' && ch <= 'f') ||
                         (ch >= 'A' && ch <= 'F');
            if (!isHex)
                return false;
        }

        return true;
    }

    private static (double H, double S, double V) RgbToHsv(Color c)
    {
        double r = c.R / 255.0;
        double g = c.G / 255.0;
        double b = c.B / 255.0;

        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;

        double h = 0.0;
        if (delta > 0.0001)
        {
            if (Math.Abs(max - r) < 0.0001)
                h = 60.0 * (((g - b) / delta) % 6.0);
            else if (Math.Abs(max - g) < 0.0001)
                h = 60.0 * (((b - r) / delta) + 2.0);
            else
                h = 60.0 * (((r - g) / delta) + 4.0);

            if (h < 0.0)
                h += 360.0;
        }

        double s = max <= 0.0001 ? 0.0 : delta / max;
        return (h, s, max);
    }

    private static Color HsvToColor(double h, double s, double v)
    {
        h = ((h % 360.0) + 360.0) % 360.0;
        double c = v * s;
        double x = c * (1.0 - Math.Abs(((h / 60.0) % 2.0) - 1.0));
        double m = v - c;

        double r, g, b;
        if (h < 60.0) (r, g, b) = (c, x, 0);
        else if (h < 120.0) (r, g, b) = (x, c, 0);
        else if (h < 180.0) (r, g, b) = (0, c, x);
        else if (h < 240.0) (r, g, b) = (0, x, c);
        else if (h < 300.0) (r, g, b) = (x, 0, c);
        else (r, g, b) = (c, 0, x);

        return Color.FromRgb(
            (byte)Math.Round(Math.Clamp((r + m) * 255.0, 0, 255)),
            (byte)Math.Round(Math.Clamp((g + m) * 255.0, 0, 255)),
            (byte)Math.Round(Math.Clamp((b + m) * 255.0, 0, 255)));
    }
}
