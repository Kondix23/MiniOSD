using LibreHardwareMonitor.Hardware;
using MiniOSD.Interop;
using MiniOSD.Models;

namespace MiniOSD.Services;

public sealed class HardwareMonitorService : IDisposable
{
    private readonly object _syncLock = new();
    private readonly UpdateVisitor _updateVisitor = new();
    private Computer? _computer;
    private bool _isOpen;
    private bool _disposed;
    private string? _initError;

    public void Initialize()
    {
        lock (_syncLock)
        {
            if (_disposed || _isOpen)
                return;

            try
            {
                _computer = new Computer
                {
                    IsCpuEnabled = true,
                    IsGpuEnabled = true,
                    IsMemoryEnabled = true,
                    IsMotherboardEnabled = false,
                    IsControllerEnabled = false,
                    IsNetworkEnabled = false,
                    IsStorageEnabled = false,
                    IsBatteryEnabled = false,
                    IsPsuEnabled = false
                };
                _computer.Open();
                _isOpen = true;
                _initError = null;
            }
            catch (Exception ex)
            {
                _initError = ex.Message;
                _isOpen = false;
            }
        }
    }

    public HardwareSnapshot ReadSnapshot()
    {
        lock (_syncLock)
        {
            if (_disposed)
                return new HardwareSnapshot(null, null, null, null, null, null, null, null);

            if (!_isOpen || _computer is null)
            {
                var (ramUsedFb, ramTotalFb, ramPctFb) = ReadRamFallback();
                return new HardwareSnapshot(
                    GpuUsagePercent: null,
                    GpuTempC: null,
                    GpuHotspotC: null,
                    CpuUsagePercent: null,
                    CpuTempC: null,
                    RamUsedGb: ramUsedFb,
                    RamTotalGb: ramTotalFb,
                    RamUsagePercent: ramPctFb,
                    IsSensorError: true,
                    ErrorMessage: _initError);
            }

            try
            {
                _computer.Accept(_updateVisitor);

                float? cpuUsage = null;
                float? cpuTemp = null;
                double? ramUsedGb = null;
                double? ramTotalGb = null;
                double? ramPct = null;

                var gpuCandidates = new List<IHardware>();

                foreach (IHardware hardware in _computer.Hardware)
                {
                    switch (hardware.HardwareType)
                    {
                        case HardwareType.Cpu:
                            ReadCpuMetrics(hardware, ref cpuUsage, ref cpuTemp);
                            break;

                        case HardwareType.GpuNvidia:
                        case HardwareType.GpuAmd:
                        case HardwareType.GpuIntel:
                            gpuCandidates.Add(hardware);
                            break;

                        case HardwareType.Memory:
                            if (hardware.Identifier.ToString().Equals("/ram", StringComparison.OrdinalIgnoreCase))
                                ReadRamMetrics(hardware, ref ramUsedGb, ref ramTotalGb, ref ramPct);
                            break;
                    }
                }

                var (gpuUsage, gpuTemp, gpuHotspot) = ReadBestGpuMetrics(gpuCandidates);

                if (ramUsedGb is null || ramTotalGb is null || ramTotalGb <= 0)
                {
                    (ramUsedGb, ramTotalGb, ramPct) = ReadRamFallback();
                }

                return new HardwareSnapshot(
                    gpuUsage,
                    gpuTemp,
                    gpuHotspot,
                    cpuUsage,
                    cpuTemp,
                    ramUsedGb,
                    ramTotalGb,
                    ramPct);
            }
            catch (Exception ex)
            {
                var (ramUsedFb, ramTotalFb, ramPctFb) = ReadRamFallback();
                return new HardwareSnapshot(
                    null, null, null, null, null,
                    ramUsedFb, ramTotalFb, ramPctFb,
                    IsSensorError: true,
                    ErrorMessage: ex.Message);
            }
        }
    }

    private static void ReadCpuMetrics(IHardware cpu, ref float? cpuUsage, ref float? cpuTemp)
    {
        var sensors = EnumerateAllSensors(cpu).ToList();

        cpuUsage ??= FindFirstValue(sensors, SensorType.Load,
            s => s.Name.Equals("CPU Total", StringComparison.OrdinalIgnoreCase),
            s => s.Name.Contains("Total", StringComparison.OrdinalIgnoreCase));

        cpuTemp ??= FindFirstValue(sensors, SensorType.Temperature,
            s => s.Value > 0f && s.Name.Equals("CPU Package", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f && s.Name.Equals("Core (Tctl/Tdie)", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f && s.Name.Contains("Tctl/Tdie", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f && s.Name.Contains("Tdie", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f && s.Name.Contains("Tctl", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f && s.Name.Equals("Core Max", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f && s.Name.Equals("Core Average", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f && s.Name.Contains("Package", StringComparison.OrdinalIgnoreCase));

        cpuTemp ??= AverageCpuCoreTemp(sensors);

        cpuTemp ??= FindFirstValue(sensors, SensorType.Temperature,
            s => s.Value > 0f && !s.Name.Contains("Distance to TjMax", StringComparison.OrdinalIgnoreCase),
            s => s.Value > 0f);
    }

    private static float? AverageCpuCoreTemp(List<ISensor> sensors)
    {
        double sum = 0;
        int count = 0;
        foreach (ISensor sensor in sensors)
        {
            if (sensor.SensorType != SensorType.Temperature ||
                !sensor.Value.HasValue ||
                !float.IsFinite(sensor.Value.Value) ||
                sensor.Value.Value <= 0f)
            {
                continue;
            }

            if (sensor.Name.StartsWith("CPU Core #", StringComparison.OrdinalIgnoreCase) &&
                !sensor.Name.Contains("Distance to TjMax", StringComparison.OrdinalIgnoreCase))
            {
                sum += sensor.Value.Value;
                count++;
            }
        }

        return count > 0 ? (float)(sum / count) : null;
    }

    private static (float? Usage, float? Temp, float? Hotspot) ReadBestGpuMetrics(List<IHardware> gpus)
    {
        if (gpus.Count == 0)
            return (null, null, null);

        // Prefer dedicated Nvidia/AMD GPUs over integrated Intel graphics when multiple GPUs exist.
        // Among the same tier, pick the GPU with the highest load (tie-breaking on hotspot presence).
        var ordered = gpus
            .Select(gpu =>
            {
                var sensors = EnumerateAllSensors(gpu).ToList();
                float? usage = FindFirstValue(sensors, SensorType.Load,
                    s => s.Name.Equals("GPU Core", StringComparison.OrdinalIgnoreCase),
                    s => s.Name.Equals("D3D 3D", StringComparison.OrdinalIgnoreCase),
                    s => s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase),
                    s => s.Value.HasValue);

                float? temp = FindFirstValue(sensors, SensorType.Temperature,
                    s => s.Value > 0f && s.Name.Equals("GPU Core", StringComparison.OrdinalIgnoreCase),
                    s => s.Value > 0f && !IsHotspotOrMemoryTemp(s.Name));

                float? hotspot = FindFirstValue(sensors, SensorType.Temperature,
                    s => s.Value > 0f && s.Name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase),
                    s => s.Value > 0f && s.Name.Contains("Hotspot", StringComparison.OrdinalIgnoreCase),
                    s => s.Value > 0f && s.Name.Contains("Junction", StringComparison.OrdinalIgnoreCase));

                int tier = gpu.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd ? 1 : 0;
                return (Tier: tier, HasHotspot: hotspot.HasValue ? 1 : 0, Usage: usage, Temp: temp, Hotspot: hotspot);
            })
            .OrderByDescending(g => g.Tier)
            .ThenByDescending(g => g.Usage ?? -1f)
            .ThenByDescending(g => g.HasHotspot)
            .First();

        return (ordered.Usage, ordered.Temp, ordered.Hotspot);
    }

    private static bool IsHotspotOrMemoryTemp(string name) =>
        name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Hotspot", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Memory", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Junction", StringComparison.OrdinalIgnoreCase);

    private static void ReadRamMetrics(
        IHardware memory,
        ref double? ramUsedGb,
        ref double? ramTotalGb,
        ref double? ramPct)
    {
        var sensors = EnumerateAllSensors(memory).ToList();
        float? used = FindFirstValue(sensors, SensorType.Data,
            s => s.Name.Equals("Memory Used", StringComparison.OrdinalIgnoreCase));
        float? available = FindFirstValue(sensors, SensorType.Data,
            s => s.Name.Equals("Memory Available", StringComparison.OrdinalIgnoreCase));
        float? load = FindFirstValue(sensors, SensorType.Load,
            s => s.Name.Equals("Memory", StringComparison.OrdinalIgnoreCase));

        if (used.HasValue && available.HasValue && (used.Value + available.Value) > 0.1f)
        {
            ramUsedGb = used.Value;
            ramTotalGb = used.Value + available.Value;
            ramPct = load.HasValue ? load.Value : (ramUsedGb / ramTotalGb) * 100.0;
        }
    }

    private static (double? UsedGb, double? TotalGb, double? Percent) ReadRamFallback()
    {
        try
        {
            var memStatus = new NativeMethods.MEMORYSTATUSEX
            {
                dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MEMORYSTATUSEX>()
            };

            if (!NativeMethods.GlobalMemoryStatusEx(ref memStatus) || memStatus.ullTotalPhys == 0)
                return (null, null, null);

            const double bytesPerGib = 1024.0 * 1024.0 * 1024.0;
            double totalGb = memStatus.ullTotalPhys / bytesPerGib;
            double usedGb = (memStatus.ullTotalPhys - memStatus.ullAvailPhys) / bytesPerGib;
            double pct = (usedGb / totalGb) * 100.0;
            return (usedGb, totalGb, pct);
        }
        catch
        {
            return (null, null, null);
        }
    }

    private static IEnumerable<ISensor> EnumerateAllSensors(IHardware hardware)
    {
        foreach (ISensor sensor in hardware.Sensors)
            yield return sensor;

        foreach (IHardware sub in hardware.SubHardware)
        {
            foreach (ISensor sensor in EnumerateAllSensors(sub))
                yield return sensor;
        }
    }

    private static float? FindFirstValue(
        List<ISensor> sensors,
        SensorType type,
        params Func<ISensor, bool>[] predicates)
    {
        foreach (var predicate in predicates)
        {
            foreach (ISensor sensor in sensors)
            {
                if (sensor.SensorType == type && sensor.Value.HasValue && float.IsFinite(sensor.Value.Value) && predicate(sensor))
                    return sensor.Value.Value;
            }
        }

        return null;
    }

    public void Dispose()
    {
        lock (_syncLock)
        {
            if (_disposed)
                return;

            _disposed = true;
            _isOpen = false;
            try
            {
                _computer?.Close();
            }
            catch
            {
                // Ignore errors while shutting down hardware access.
            }
            _computer = null;
        }
    }

    private sealed class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer) => computer.Traverse(this);

        public void VisitHardware(IHardware hardware)
        {
            try
            {
                hardware.Update();
            }
            catch
            {
                // Keep polling other devices if one hardware driver fails.
            }

            foreach (IHardware subHardware in hardware.SubHardware)
                subHardware.Accept(this);
        }

        public void VisitSensor(ISensor sensor) { }

        public void VisitParameter(IParameter parameter) { }
    }
}
