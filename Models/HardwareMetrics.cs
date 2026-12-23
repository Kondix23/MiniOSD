namespace MiniOSD.Models;

public enum PresentMonStatus
{
    Disabled,
    Running,
    MissingExecutable,
    Starting,
    Error
}

public sealed record PresentMonSnapshot(
    PresentMonStatus Status,
    double? Fps,
    string? DetailMessage = null);

public sealed record HardwareSnapshot(
    float? GpuUsagePercent,
    float? GpuTempC,
    float? GpuHotspotC,
    float? CpuUsagePercent,
    float? CpuTempC,
    double? RamUsedGb,
    double? RamTotalGb,
    double? RamUsagePercent,
    bool IsSensorError = false,
    string? ErrorMessage = null);
