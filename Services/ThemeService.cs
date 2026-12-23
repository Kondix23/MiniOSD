using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using MiniOSD.Models;

namespace MiniOSD.Services;

public static class ThemeService
{
    private const string PersonalizeKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static bool IsDark { get; private set; }
    public static AppThemeMode CurrentMode { get; private set; } = AppThemeMode.System;

    public static event Action<bool>? ThemeChanged;

    public static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath);
            if (key?.GetValue("AppsUseLightTheme") is int value)
                return value == 0;
        }
        catch
        {
            // Default to light theme if registry value cannot be read.
        }

        return false;
    }

    public static bool ResolveIsDark(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Dark => true,
        AppThemeMode.Light => false,
        _ => IsSystemDarkMode()
    };

    public static void Apply(AppThemeMode mode, bool notify = true)
    {
        CurrentMode = Enum.IsDefined(mode) ? mode : AppThemeMode.System;
        bool nextIsDark = ResolveIsDark(CurrentMode);
        bool changed = IsDark != nextIsDark;
        IsDark = nextIsDark;

        if (Application.Current?.Resources is { } resources)
            ApplyPalette(resources, nextIsDark);

        if (notify)
            ThemeChanged?.Invoke(nextIsDark);
        else if (changed)
            ThemeChanged?.Invoke(nextIsDark);
    }

    public static void HandleSystemPreferenceChanged()
    {
        if (CurrentMode != AppThemeMode.System)
            return;

        bool nextIsDark = IsSystemDarkMode();
        if (nextIsDark == IsDark)
            return;

        IsDark = nextIsDark;
        if (Application.Current?.Resources is { } resources)
            ApplyPalette(resources, nextIsDark);

        ThemeChanged?.Invoke(nextIsDark);
    }

    private static void ApplyPalette(ResourceDictionary res, bool dark)
    {
        if (dark)
        {
            SetBrush(res, "BgPrimaryBrush", 0x11, 0x13, 0x18);
            SetBrush(res, "BgCardBrush", 0x1C, 0x1F, 0x26);
            SetBrush(res, "BgCardHoverBrush", 0x25, 0x2A, 0x34);
            SetBrush(res, "BgInputBrush", 0x24, 0x29, 0x33);
            SetBrush(res, "BgInputHoverBrush", 0x2D, 0x33, 0x40);
            SetBrush(res, "BgPopupBrush", 0x21, 0x26, 0x30);
            SetBrush(res, "BorderBrush", 0x2C, 0x32, 0x3E);
            SetBrush(res, "ButtonBorderBrush", 0x33, 0x3B, 0x49);
            SetBrush(res, "ButtonBorderHoverBrush", 0x47, 0x52, 0x66);
            SetBrush(res, "ButtonHoverBrush", 0x27, 0x2D, 0x38);
            SetBrush(res, "ButtonPressedBrush", 0x1F, 0x24, 0x2E);
            SetBrush(res, "SeparatorBrush", 0x28, 0x2E, 0x3A);
            SetBrush(res, "RowSeparatorBrush", 0x25, 0x2B, 0x36);
            SetBrush(res, "PillHoverBrush", 0x30, 0x37, 0x46);
            SetBrush(res, "PillPressedBrush", 0x39, 0x41, 0x52);
            SetBrush(res, "ToggleOffTrackBrush", 0x3A, 0x41, 0x4F);
            SetBrush(res, "ToggleOffTrackHoverBrush", 0x47, 0x50, 0x61);
            SetBrush(res, "SliderTrackBrush", 0x31, 0x38, 0x46);
            SetBrush(res, "SliderThumbBorderBrush", 0x4B, 0x55, 0x68);
            SetBrush(res, "ScrollThumbBrush", 0x46, 0x4E, 0x5E);
            SetBrush(res, "TextPrimaryBrush", 0xF1, 0xF5, 0xF9);
            SetBrush(res, "TextSecondaryBrush", 0xA1, 0xAA, 0xB8);
            SetBrush(res, "TextMutedBrush", 0x7C, 0x86, 0x97);
            SetBrush(res, "AccentBrush", 0x14, 0xC8, 0xAA);
            SetBrush(res, "AccentHoverBrush", 0x2D, 0xD4, 0xB8);
            SetBrush(res, "AccentStrongBrush", 0x5E, 0xEA, 0xD4);
            SetBrush(res, "AccentSoftBrush", 0x14, 0x30, 0x2C);
            SetBrush(res, "AccentBorderBrush", 0x25, 0x5E, 0x56);
            SetBrush(res, "PrimaryButtonBgBrush", 0x0D, 0x8A, 0x7B);
            SetBrush(res, "PrimaryButtonHoverBgBrush", 0x0F, 0x9D, 0x8C);
            SetBrush(res, "PrimaryButtonPressedBgBrush", 0x0A, 0x6B, 0x60);
            SetBrush(res, "DangerBgBrush", 0x33, 0x1B, 0x1F);
            SetBrush(res, "DangerBorderBrush", 0x63, 0x2B, 0x34);
            SetBrush(res, "DangerHoverBgBrush", 0x45, 0x22, 0x28);
            SetBrush(res, "DangerHoverBorderBrush", 0x8C, 0x39, 0x46);
            SetBrush(res, "DangerPressedBgBrush", 0x54, 0x27, 0x2F);
            SetBrush(res, "DangerTextBrush", 0xFC, 0xA5, 0xA5);
            SetBrush(res, "SuccessBrush", 0x4A, 0xDE, 0x80);
            SetBrush(res, "WarningBrush", 0xFB, 0xBF, 0x24);
            SetBrush(res, "DangerBrush", 0xF8, 0x71, 0x71);
            SetBrush(res, "GripBrush", 0x55, 0x5F, 0x70);
            SetBrush(res, "CloseIconBgBrush", 0x28, 0x2E, 0x3A);
            SetBrush(res, "CloseIconHoverBrush", 0x35, 0x3D, 0x4D);
            SetBrush(res, "SwatchIdleBorderBrush", 0x45, 0xFF, 0xFF, 0xFF);
        }
        else
        {
            SetBrush(res, "BgPrimaryBrush", 0xF2, 0xF2, 0xF7);
            SetBrush(res, "BgCardBrush", 0xFF, 0xFF, 0xFF);
            SetBrush(res, "BgCardHoverBrush", 0xF7, 0xF8, 0xFA);
            SetBrush(res, "BgInputBrush", 0xF2, 0xF3, 0xF7);
            SetBrush(res, "BgInputHoverBrush", 0xEC, 0xEE, 0xF3);
            SetBrush(res, "BgPopupBrush", 0xFF, 0xFF, 0xFF);
            SetBrush(res, "BorderBrush", 0xE5, 0xE7, 0xEB);
            SetBrush(res, "ButtonBorderBrush", 0xDD, 0xE1, 0xE8);
            SetBrush(res, "ButtonBorderHoverBrush", 0xCB, 0xD2, 0xDC);
            SetBrush(res, "ButtonHoverBrush", 0xF4, 0xF5, 0xF8);
            SetBrush(res, "ButtonPressedBrush", 0xEA, 0xED, 0xF2);
            SetBrush(res, "SeparatorBrush", 0xEC, 0xEE, 0xF2);
            SetBrush(res, "RowSeparatorBrush", 0xF1, 0xF2, 0xF6);
            SetBrush(res, "PillHoverBrush", 0xE7, 0xEA, 0xEF);
            SetBrush(res, "PillPressedBrush", 0xDC, 0xE1, 0xE8);
            SetBrush(res, "ToggleOffTrackBrush", 0xD6, 0xD9, 0xE0);
            SetBrush(res, "ToggleOffTrackHoverBrush", 0xC7, 0xCB, 0xD4);
            SetBrush(res, "SliderTrackBrush", 0xE5, 0xE7, 0xEB);
            SetBrush(res, "SliderThumbBorderBrush", 0xD1, 0xD5, 0xDB);
            SetBrush(res, "ScrollThumbBrush", 0xC7, 0xC7, 0xCC);
            SetBrush(res, "TextPrimaryBrush", 0x18, 0x18, 0x1B);
            SetBrush(res, "TextSecondaryBrush", 0x6B, 0x72, 0x80);
            SetBrush(res, "TextMutedBrush", 0x8E, 0x8E, 0x93);
            SetBrush(res, "AccentBrush", 0x10, 0xB9, 0x9D);
            SetBrush(res, "AccentHoverBrush", 0x0D, 0x9F, 0x87);
            SetBrush(res, "AccentStrongBrush", 0x0F, 0x76, 0x6E);
            SetBrush(res, "AccentSoftBrush", 0xE4, 0xF7, 0xF3);
            SetBrush(res, "AccentBorderBrush", 0x99, 0xE6, 0xD8);
            SetBrush(res, "PrimaryButtonBgBrush", 0x0F, 0x76, 0x6E);
            SetBrush(res, "PrimaryButtonHoverBgBrush", 0x0D, 0x63, 0x5C);
            SetBrush(res, "PrimaryButtonPressedBgBrush", 0x0B, 0x4F, 0x4A);
            SetBrush(res, "DangerBgBrush", 0xFE, 0xF2, 0xF2);
            SetBrush(res, "DangerBorderBrush", 0xFE, 0xCA, 0xCA);
            SetBrush(res, "DangerHoverBgBrush", 0xFE, 0xE2, 0xE2);
            SetBrush(res, "DangerHoverBorderBrush", 0xFC, 0xA5, 0xA5);
            SetBrush(res, "DangerPressedBgBrush", 0xFE, 0xCA, 0xCA);
            SetBrush(res, "DangerTextBrush", 0xDC, 0x26, 0x26);
            SetBrush(res, "SuccessBrush", 0x16, 0xA3, 0x4A);
            SetBrush(res, "WarningBrush", 0xD9, 0x77, 0x06);
            SetBrush(res, "DangerBrush", 0xDC, 0x26, 0x26);
            SetBrush(res, "GripBrush", 0xC4, 0xC7, 0xCE);
            SetBrush(res, "CloseIconBgBrush", 0xF2, 0xF3, 0xF7);
            SetBrush(res, "CloseIconHoverBrush", 0xE5, 0xE7, 0xEB);
            SetBrush(res, "SwatchIdleBorderBrush", 0x2E, 0x00, 0x00, 0x00);
        }
    }

    private static void SetBrush(ResourceDictionary res, string key, byte r, byte g, byte b) =>
        SetBrush(res, key, 0xFF, r, g, b);

    private static void SetBrush(ResourceDictionary res, string key, byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        res[key] = brush;
    }
}
