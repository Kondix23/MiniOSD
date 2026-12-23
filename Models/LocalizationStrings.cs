namespace MiniOSD.Models;

public sealed class LocalizationStrings
{
    public required string Code { get; init; }
    public required string NativeName { get; init; }
    public required string AutoLanguageLabel { get; init; }

    // Settings window header & status
    public required string SettingsTitle { get; init; }
    public required string HeaderSubtitle { get; init; }
    public required string StatusInitializing { get; init; }
    public required string StatusSensorErrorFormat { get; init; }
    public required string StatusPawnIoMissing { get; init; }
    public required string ButtonGetPawnIo { get; init; }
    public required string TooltipGetPawnIo { get; init; }
    public required string StatusPresentMonActiveFpsFormat { get; init; }
    public required string StatusPresentMonActiveWaiting { get; init; }
    public required string StatusPresentMonStarting { get; init; }
    public required string StatusPresentMonMissing { get; init; }
    public required string StatusPresentMonErrorDefault { get; init; }
    public required string StatusPresentMonErrorFormat { get; init; }
    public required string StatusFpsDisabled { get; init; }

    // Metrics & order card
    public required string SectionMetricsTitle { get; init; }
    public required string SectionMetricsHint { get; init; }
    public required string DragGripTooltip { get; init; }
    public required string ColorSwatchTooltip { get; init; }
    public required string MetricFps { get; init; }
    public required string MetricGpuUsage { get; init; }
    public required string MetricGpuTemp { get; init; }
    public required string MetricGpuHotspot { get; init; }
    public required string MetricCpuUsage { get; init; }
    public required string MetricCpuTemp { get; init; }
    public required string MetricRamUsage { get; init; }
    public required string RamFormatLabel { get; init; }
    public required string RamFormatUsedGb { get; init; }
    public required string RamFormatPercent { get; init; }
    public required string RamFormatUsedGbAndPercent { get; init; }
    public required string RamFormatUsedOfTotal { get; init; }
    public required string RamFormatFull { get; init; }
    public required string ButtonResetColors { get; init; }
    public required string TooltipResetColors { get; init; }

    // Appearance & background card
    public required string SectionAppearanceTitle { get; init; }
    public required string BgOpacityLabel { get; init; }
    public required string BgOpacityTransparentFormat { get; init; }
    public required string PresetBgNone { get; init; }
    public required string PresetBgLight { get; init; }
    public required string PresetBgMedium { get; init; }
    public required string PresetBgDark { get; init; }
    public required string BgColorLabel { get; init; }
    public required string ButtonCustomColor { get; init; }
    public required string CheckTextShadow { get; init; }
    public required string CheckThinBorder { get; init; }
    public required string FontSizeLabel { get; init; }

    // Refresh rate card
    public required string SectionRefreshTitle { get; init; }

    // System & startup card
    public required string SectionSystemTitle { get; init; }
    public required string LanguageLabel { get; init; }
    public required string CheckStartWithWindows { get; init; }
    public required string CheckStartWithWindowsSub { get; init; }
    public required string CheckStartMinimized { get; init; }
    public required string CheckStartMinimizedSub { get; init; }
    public required string CheckMinimizeToTray { get; init; }
    public required string CheckMinimizeToTraySub { get; init; }

    // Footer
    public required string MoveModeHint { get; init; }
    public required string ButtonHideOverlay { get; init; }
    public required string ButtonShowOverlay { get; init; }
    public required string ButtonUnlockPosition { get; init; }
    public required string ButtonLockPosition { get; init; }
    public required string ButtonClose { get; init; }
    public required string ConfigPathFormat { get; init; }

    // Dialogs & errors
    public required string ErrorTaskSchedulerFormat { get; init; }
    public required string ErrorTaskSchedulerArgFormat { get; init; }
    public required string ErrorOpenBrowserFormat { get; init; }
    public required string ErrorResolveExePath { get; init; }
    public required string ErrorTaskConfigFormat { get; init; }
    public required string ErrorTaskDeleteFormat { get; init; }
    public required string ErrorStartSchtasks { get; init; }
    public required string ErrorSchtasksExitCodeFormat { get; init; }
    public required string PresentMonMissingDetailFormat { get; init; }
    public required string PresentMonStartFailed { get; init; }
    public required string PresentMonExitedFormat { get; init; }
    public required string PresentMonErrorFormat { get; init; }

    // Overlay window
    public required string OverlayMissingPmShort { get; init; }
    public required string OverlayErrorPmShort { get; init; }
    public required string OverlayMoveTooltip { get; init; }

    // Color picker window
    public required string PickerWindowTitle { get; init; }
    public required string PickerMetricTitleFormat { get; init; }
    public required string PickerBackgroundTitle { get; init; }
    public required string PickerSubtitle { get; init; }
    public required string PickerCloseTooltip { get; init; }
    public required string PickerPrevColorTooltip { get; init; }
    public required string PickerNewColorTooltip { get; init; }
    public required string PickerButtonDefault { get; init; }
    public required string PickerButtonCancel { get; init; }
    public required string PickerButtonDone { get; init; }

    // System tray
    public required string TrayTooltip { get; init; }
    public required string TrayOpenSettings { get; init; }
    public required string TrayHideOverlay { get; init; }
    public required string TrayShowOverlay { get; init; }
    public required string TrayUnlockPosition { get; init; }
    public required string TrayLockPosition { get; init; }
    public required string TrayExit { get; init; }

    // App theme switcher (Sun / Moon toggle)
    public required string ThemeLight { get; init; }
    public required string ThemeDark { get; init; }
    public required string ThemeSystemFormat { get; init; }
    public required string ThemeToggleTooltipFormat { get; init; }
}
