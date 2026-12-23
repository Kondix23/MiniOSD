using System.Drawing;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Color = System.Drawing.Color;
using Pen = System.Drawing.Pen;

namespace MiniOSD.Services;

public sealed class TrayIconService : IDisposable
{
    private static readonly Uri IconUri = new("pack://application:,,,/MiniOSD;component/Assets/MiniOSD.ico");

    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly ToolStripMenuItem _openSettingsItem;
    private readonly ToolStripMenuItem _toggleOverlayItem;
    private readonly ToolStripMenuItem _toggleMoveModeItem;
    private readonly ToolStripMenuItem _exitItem;
    private readonly Icon _trayIcon;
    private readonly Font _menuFont;
    private readonly Font _menuBoldFont;
    private bool _overlayVisible;
    private bool _moveModeUnlocked;
    private bool _disposed;

    public event Action? OpenSettingsRequested;
    public event Action? ToggleOverlayRequested;
    public event Action? ToggleMoveModeRequested;
    public event Action? ExitRequested;

    public TrayIconService(bool initialOverlayVisible)
    {
        _overlayVisible = initialOverlayVisible;
        _trayIcon = LoadTrayIcon();

        _menuFont = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Regular);
        _menuBoldFont = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold);

        _contextMenu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            Padding = new Padding(4, 5, 4, 5),
            Font = _menuFont
        };

        _openSettingsItem = new ToolStripMenuItem
        {
            Font = _menuBoldFont,
            Padding = new Padding(8, 5, 12, 5)
        };
        _openSettingsItem.Click += (_, _) => RaiseOnUiThread(OpenSettingsRequested);

        _toggleOverlayItem = new ToolStripMenuItem
        {
            Padding = new Padding(8, 5, 12, 5)
        };
        _toggleOverlayItem.Click += (_, _) => RaiseOnUiThread(ToggleOverlayRequested);

        _toggleMoveModeItem = new ToolStripMenuItem
        {
            Padding = new Padding(8, 5, 12, 5)
        };
        _toggleMoveModeItem.Click += (_, _) => RaiseOnUiThread(ToggleMoveModeRequested);

        var separator = new ToolStripSeparator
        {
            Margin = new Padding(0, 3, 0, 3)
        };

        _exitItem = new ToolStripMenuItem
        {
            Tag = "exit",
            Padding = new Padding(8, 5, 12, 5)
        };
        _exitItem.Click += (_, _) => RaiseOnUiThread(ExitRequested);

        _contextMenu.Items.Add(_openSettingsItem);
        _contextMenu.Items.Add(_toggleOverlayItem);
        _contextMenu.Items.Add(_toggleMoveModeItem);
        _contextMenu.Items.Add(separator);
        _contextMenu.Items.Add(_exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            ContextMenuStrip = _contextMenu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => RaiseOnUiThread(OpenSettingsRequested);

        ApplyTheme(ThemeService.IsDark);
        ApplyLocalization();
    }

    public ImageSource CreateWindowIconSource() => BitmapFrame.Create(IconUri);

    /// <summary>
    /// Returns the largest embedded icon frame (256x256) for crisp UI header rendering.
    /// </summary>
    public static ImageSource CreateAppLogoSource()
    {
        var decoder = BitmapDecoder.Create(IconUri, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var bestFrame = decoder.Frames
            .OrderByDescending(f => f.PixelWidth)
            .FirstOrDefault();
        if (bestFrame is not null)
        {
            bestFrame.Freeze();
            return bestFrame;
        }

        return BitmapFrame.Create(IconUri);
    }

    public void ApplyTheme(bool isDark)
    {
        var bg = isDark ? Color.FromArgb(30, 34, 42) : Color.FromArgb(255, 255, 255);
        var fg = isDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(24, 24, 27);
        var danger = isDark ? Color.FromArgb(252, 165, 165) : Color.FromArgb(220, 38, 38);

        _contextMenu.Renderer = new AdaptiveMenuRenderer(isDark);
        _contextMenu.BackColor = bg;
        _contextMenu.ForeColor = fg;
        _openSettingsItem.ForeColor = fg;
        _toggleOverlayItem.ForeColor = fg;
        _toggleMoveModeItem.ForeColor = fg;
        _exitItem.ForeColor = danger;
    }

    public void ApplyLocalization()
    {
        var s = LocalizationService.Current;
        _openSettingsItem.Text = s.TrayOpenSettings;
        _toggleOverlayItem.Text = _overlayVisible ? s.TrayHideOverlay : s.TrayShowOverlay;
        _toggleMoveModeItem.Text = _moveModeUnlocked ? s.TrayLockPosition : s.TrayUnlockPosition;
        _exitItem.Text = s.TrayExit;
        _notifyIcon.Text = s.TrayTooltip.Length > 63 ? s.TrayTooltip[..63] : s.TrayTooltip;
    }

    public void UpdateOverlayVisibility(bool isVisible)
    {
        _overlayVisible = isVisible;
        _toggleOverlayItem.Text = isVisible
            ? LocalizationService.Current.TrayHideOverlay
            : LocalizationService.Current.TrayShowOverlay;
    }

    public void UpdateMoveMode(bool isUnlocked)
    {
        _moveModeUnlocked = isUnlocked;
        _toggleMoveModeItem.Text = isUnlocked
            ? LocalizationService.Current.TrayLockPosition
            : LocalizationService.Current.TrayUnlockPosition;
    }

    private static void RaiseOnUiThread(Action? handler)
    {
        if (handler is null)
            return;

        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher)
            dispatcher.BeginInvoke(handler);
        else
            handler();
    }

    private static Icon LoadTrayIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(IconUri);
        if (resource is not null)
        {
            using var stream = resource.Stream;
            return new Icon(stream, SystemInformation.SmallIconSize);
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _menuBoldFont.Dispose();
        _menuFont.Dispose();
        _trayIcon.Dispose();
    }

    private sealed class AdaptiveMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly bool _isDark;

        public AdaptiveMenuRenderer(bool isDark) : base(new AdaptiveColorTable(isDark))
        {
            _isDark = isDark;
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled)
            {
                var rect = new Rectangle(4, 1, Math.Max(0, e.Item.Width - 8), Math.Max(0, e.Item.Height - 2));
                var hoverColor = e.Item.Tag is "exit"
                    ? (_isDark ? Color.FromArgb(62, 30, 35) : Color.FromArgb(254, 242, 242))
                    : (_isDark ? Color.FromArgb(22, 50, 46) : Color.FromArgb(228, 247, 243));
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var path = CreateRoundedRect(rect, 6);
                using var brush = new SolidBrush(hoverColor);
                e.Graphics.FillPath(brush, path);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item.Tag is "exit")
            {
                e.TextColor = _isDark ? Color.FromArgb(252, 165, 165) : Color.FromArgb(220, 38, 38);
            }
            else if (e.Item.Selected)
            {
                e.TextColor = _isDark ? Color.FromArgb(94, 234, 212) : Color.FromArgb(15, 118, 110);
            }
            else
            {
                e.TextColor = _isDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(24, 24, 27);
            }

            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            var sepColor = _isDark ? Color.FromArgb(46, 53, 66) : Color.FromArgb(236, 238, 242);
            using var pen = new Pen(sepColor);
            e.Graphics.DrawLine(pen, 10, y, e.Item.Width - 10, y);
        }

        private static System.Drawing.Drawing2D.GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return path;

            int d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    private sealed class AdaptiveColorTable : ProfessionalColorTable
    {
        private readonly Color _bg;
        private readonly Color _hover;
        private readonly Color _border;

        public AdaptiveColorTable(bool isDark)
        {
            _bg = isDark ? Color.FromArgb(30, 34, 42) : Color.FromArgb(255, 255, 255);
            _hover = isDark ? Color.FromArgb(22, 50, 46) : Color.FromArgb(228, 247, 243);
            _border = isDark ? Color.FromArgb(49, 56, 70) : Color.FromArgb(229, 231, 235);
        }

        public override Color ToolStripDropDownBackground => _bg;
        public override Color MenuBorder => _border;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => _hover;
        public override Color ImageMarginGradientBegin => _bg;
        public override Color ImageMarginGradientMiddle => _bg;
        public override Color ImageMarginGradientEnd => _bg;
    }
}
