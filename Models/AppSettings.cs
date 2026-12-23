namespace MiniOSD.Models;

public enum MetricKind
{
    Fps,
    GpuUsage,
    GpuTemp,
    GpuHotspot,
    CpuUsage,
    CpuTemp,
    RamUsage
}

public enum RamDisplayFormat
{
    UsedGb,
    Percent,
    UsedGbAndPercent,
    UsedOfTotal,
    UsedOfTotalAndPercent
}

public enum AppThemeMode
{
    System,
    Light,
    Dark
}

public sealed class AppSettings
{
    public static readonly MetricKind[] DefaultMetricOrder =
    [
        MetricKind.Fps,
        MetricKind.GpuUsage,
        MetricKind.GpuTemp,
        MetricKind.GpuHotspot,
        MetricKind.CpuUsage,
        MetricKind.CpuTemp,
        MetricKind.RamUsage
    ];

    public static readonly IReadOnlyDictionary<MetricKind, string> DefaultMetricColors = new Dictionary<MetricKind, string>
    {
        [MetricKind.Fps] = "#4ADE80",        // Zielony
        [MetricKind.GpuUsage] = "#38BDF8",   // Błękitny (GPU)
        [MetricKind.GpuTemp] = "#38BDF8",    // Błękitny (GPU)
        [MetricKind.GpuHotspot] = "#FB923C", // Pomarańczowy (Hotspot)
        [MetricKind.CpuUsage] = "#C084FC",   // Fioletowy (CPU)
        [MetricKind.CpuTemp] = "#C084FC",    // Fioletowy (CPU)
        [MetricKind.RamUsage] = "#FACC15"    // Żółty (RAM)
    };

    public bool ShowFps { get; set; } = true;
    public bool ShowGpuUsage { get; set; } = true;
    public bool ShowGpuTemp { get; set; } = true;
    public bool ShowGpuHotspot { get; set; } = true;
    public bool ShowCpuUsage { get; set; } = true;
    public bool ShowCpuTemp { get; set; } = true;
    public bool ShowRamUsage { get; set; } = true;

    public List<MetricKind> MetricOrder { get; set; } = [.. DefaultMetricOrder];
    public Dictionary<MetricKind, string> MetricColors { get; set; } = new(DefaultMetricColors);
    public RamDisplayFormat RamDisplayFormat { get; set; } = RamDisplayFormat.UsedGb;
    public int RefreshIntervalMs { get; set; } = 1000;

    // Fully transparent overlay background by default so games stay unobstructed.
    public string OverlayBackgroundColor { get; set; } = "#0A0C10";
    public double OverlayBackgroundOpacity { get; set; } = 0.0;
    public double OverlayFontSize { get; set; } = 13.0;
    public bool OverlayShowBorder { get; set; }
    public bool OverlayTextShadow { get; set; } = true;

    public string Language { get; set; } = "auto";
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.System;
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; }
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool OverlayVisible { get; set; } = true;

    public double OverlayLeft { get; set; } = 16;
    public double OverlayTop { get; set; } = 16;

    public bool IsMetricEnabled(MetricKind kind) => kind switch
    {
        MetricKind.Fps => ShowFps,
        MetricKind.GpuUsage => ShowGpuUsage,
        MetricKind.GpuTemp => ShowGpuTemp,
        MetricKind.GpuHotspot => ShowGpuHotspot,
        MetricKind.CpuUsage => ShowCpuUsage,
        MetricKind.CpuTemp => ShowCpuTemp,
        MetricKind.RamUsage => ShowRamUsage,
        _ => false
    };

    public void SetMetricEnabled(MetricKind kind, bool enabled)
    {
        switch (kind)
        {
            case MetricKind.Fps: ShowFps = enabled; break;
            case MetricKind.GpuUsage: ShowGpuUsage = enabled; break;
            case MetricKind.GpuTemp: ShowGpuTemp = enabled; break;
            case MetricKind.GpuHotspot: ShowGpuHotspot = enabled; break;
            case MetricKind.CpuUsage: ShowCpuUsage = enabled; break;
            case MetricKind.CpuTemp: ShowCpuTemp = enabled; break;
            case MetricKind.RamUsage: ShowRamUsage = enabled; break;
        }
    }

    public string GetMetricColor(MetricKind kind)
    {
        if (MetricColors is not null && MetricColors.TryGetValue(kind, out string? hex) && !string.IsNullOrWhiteSpace(hex))
            return hex;

        return DefaultMetricColors.TryGetValue(kind, out string? fallback) ? fallback : "#F8FAFC";
    }

    public void SetMetricColor(MetricKind kind, string hex)
    {
        MetricColors ??= new Dictionary<MetricKind, string>(DefaultMetricColors);
        MetricColors[kind] = hex;
    }

    public void ResetMetricColors()
    {
        MetricColors = new Dictionary<MetricKind, string>(DefaultMetricColors);
    }

    public void Normalize()
    {
        var normalized = new List<MetricKind>(DefaultMetricOrder.Length);
        if (MetricOrder is not null)
        {
            foreach (var kind in MetricOrder)
            {
                if (Enum.IsDefined(kind) && !normalized.Contains(kind))
                    normalized.Add(kind);
            }
        }

        foreach (var kind in DefaultMetricOrder)
        {
            if (!normalized.Contains(kind))
                normalized.Add(kind);
        }

        MetricOrder = normalized;

        MetricColors ??= new Dictionary<MetricKind, string>();
        foreach (var (kind, defaultHex) in DefaultMetricColors)
        {
            if (!MetricColors.TryGetValue(kind, out string? hex) || string.IsNullOrWhiteSpace(hex))
                MetricColors[kind] = defaultHex;
        }

        if (!Enum.IsDefined(RamDisplayFormat))
            RamDisplayFormat = RamDisplayFormat.UsedGb;

        RefreshIntervalMs = Math.Clamp(RefreshIntervalMs, 100, 5000);
        OverlayBackgroundOpacity = Math.Clamp(OverlayBackgroundOpacity, 0.0, 1.0);
        OverlayFontSize = Math.Clamp(OverlayFontSize, 9.0, 26.0);

        if (string.IsNullOrWhiteSpace(OverlayBackgroundColor))
            OverlayBackgroundColor = "#0A0C10";

        if (string.IsNullOrWhiteSpace(Language))
            Language = "auto";

        if (!Enum.IsDefined(ThemeMode))
            ThemeMode = AppThemeMode.System;
    }
}
