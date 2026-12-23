using System.Diagnostics;
using System.Globalization;
using System.IO;
using MiniOSD.Interop;
using MiniOSD.Models;

namespace MiniOSD.Services;

public sealed class PresentMonService : IDisposable
{
    private const string SessionName = "MiniOSD_PresentMon";
    private const long FrameWindowMs = 1000;
    // PresentMon 2.6.x flushes stdout in ~1 s batches; keep a 3 s window so FPS doesn't flicker to "--".
    private const long ActiveProcessTimeoutMs = 3000;

    private static readonly HashSet<string> IgnoredProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "dwm.exe",
        "csrss.exe",
        "MiniOSD.exe",
        "PresentMon.exe",
        "explorer.exe",
        "ShellExperienceHost.exe",
        "StartMenuExperienceHost.exe",
        "SearchHost.exe",
        "TextInputHost.exe",
        "ApplicationFrameHost.exe",
        "LockApp.exe"
    };

    private static readonly string[][] ArgumentProfiles =
    [
        ["--session_name", SessionName, "--output_stdout", "--stop_existing_session", "--no_console_stats", "--exclude", "dwm.exe"],
        ["-session_name", SessionName, "-output_stdout", "-stop_existing_session", "-no_top"],
        ["--output_stdout", "--stop_existing_session"]
    ];

    private readonly object _stateLock = new();
    private readonly object _framesLock = new();
    private readonly Dictionary<uint, ProcessFrameBuffer> _processFrames = new();
    private readonly uint _ownPid = (uint)Environment.ProcessId;

    private CancellationTokenSource? _cts;
    private Task? _runnerTask;
    private Process? _currentProcess;
    private bool _enabled;
    private bool _disposed;

    private PresentMonStatus _status = PresentMonStatus.Disabled;
    private string? _detailMessage;

    public string PresentMonPath { get; } = Path.Combine(AppContext.BaseDirectory, "PresentMon.exe");

    public void SetEnabled(bool enabled)
    {
        lock (_stateLock)
        {
            if (_disposed)
                return;

            if (_enabled == enabled)
            {
                if (enabled && _status == PresentMonStatus.MissingExecutable && File.Exists(PresentMonPath))
                    StartLoopLocked();
                return;
            }

            _enabled = enabled;
            if (enabled)
                StartLoopLocked();
            else
                StopLoopLocked(PresentMonStatus.Disabled, null);
        }
    }

    public PresentMonSnapshot GetSnapshot()
    {
        PresentMonStatus status;
        string? detail;
        bool hasFile = File.Exists(PresentMonPath);

        lock (_stateLock)
        {
            if (!_enabled)
                return new PresentMonSnapshot(PresentMonStatus.Disabled, null);

            if (!hasFile)
            {
                _status = PresentMonStatus.MissingExecutable;
                _detailMessage = LocalizationService.Format(LocalizationService.Current.PresentMonMissingDetailFormat, PresentMonPath);
                return new PresentMonSnapshot(_status, null, _detailMessage);
            }

            status = _status;
            detail = _detailMessage;
        }

        if (status != PresentMonStatus.Running)
            return new PresentMonSnapshot(status, null, detail);

        double? fps = ComputeCurrentFps();
        return new PresentMonSnapshot(status, fps, detail);
    }

    private void StartLoopLocked()
    {
        StopLoopLocked(PresentMonStatus.Starting, null);

        if (!File.Exists(PresentMonPath))
        {
            _status = PresentMonStatus.MissingExecutable;
            _detailMessage = LocalizationService.Format(LocalizationService.Current.PresentMonMissingDetailFormat, PresentMonPath);
            return;
        }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _status = PresentMonStatus.Starting;
        _detailMessage = null;
        _runnerTask = Task.Run(() => RunLoopAsync(token), token);
    }

    private void StopLoopLocked(PresentMonStatus newStatus, string? detail)
    {
        _cts?.Cancel();
        KillCurrentProcessLocked();
        _cts?.Dispose();
        _cts = null;
        _runnerTask = null;

        lock (_framesLock)
        {
            _processFrames.Clear();
        }

        NativeMethods.StopEtwSession(SessionName);

        _status = newStatus;
        _detailMessage = detail;
    }

    private void KillCurrentProcessLocked()
    {
        if (_currentProcess is null)
            return;

        try
        {
            if (!_currentProcess.HasExited)
                _currentProcess.Kill(entireProcessTree: true);
        }
        catch
        {
            // Ignore race if process exited concurrently.
        }
        finally
        {
            _currentProcess.Dispose();
            _currentProcess = null;
        }
    }

    private async Task RunLoopAsync(CancellationToken token)
    {
        int profileIndex = 0;

        while (!token.IsCancellationRequested)
        {
            if (!File.Exists(PresentMonPath))
            {
                lock (_stateLock)
                {
                    _status = PresentMonStatus.MissingExecutable;
                    _detailMessage = LocalizationService.Format(LocalizationService.Current.PresentMonMissingDetailFormat, PresentMonPath);
                }
                try
                {
                    await Task.Delay(2500, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                continue;
            }

            string[] args = ArgumentProfiles[profileIndex];
            long startTicks = Environment.TickCount64;
            bool receivedHeader = false;
            string? lastErrorLine = null;

            try
            {
                var psi = new ProcessStartInfo(PresentMonPath)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                foreach (string arg in args)
                    psi.ArgumentList.Add(arg);

                using var process = new Process { StartInfo = psi };
                if (!process.Start())
                {
                    SetError(LocalizationService.Current.PresentMonStartFailed);
                    await Task.Delay(3000, token).ConfigureAwait(false);
                    continue;
                }

                lock (_stateLock)
                {
                    if (token.IsCancellationRequested)
                    {
                        try { process.Kill(entireProcessTree: true); } catch { }
                        break;
                    }
                    _currentProcess = process;
                    _status = PresentMonStatus.Running;
                    _detailMessage = null;
                }

                var stderrTask = Task.Run(async () =>
                {
                    try
                    {
                        while (!token.IsCancellationRequested)
                        {
                            string? errLine = await process.StandardError.ReadLineAsync(token).ConfigureAwait(false);
                            if (errLine is null)
                                break;
                            if (!string.IsNullOrWhiteSpace(errLine))
                                lastErrorLine = errLine.Trim();
                        }
                    }
                    catch
                    {
                        // Stream closed or cancelled.
                    }
                }, token);

                CsvColumnMap? columnMap = null;
                while (!token.IsCancellationRequested)
                {
                    string? line = await process.StandardOutput.ReadLineAsync(token).ConfigureAwait(false);
                    if (line is null)
                        break;

                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    if (columnMap is null)
                    {
                        if (TryParseHeader(line, out var parsedMap))
                        {
                            columnMap = parsedMap;
                            receivedHeader = true;
                        }
                        continue;
                    }

                    ProcessCsvRow(line, columnMap);
                }

                await Task.WhenAny(stderrTask, Task.Delay(250, CancellationToken.None)).ConfigureAwait(false);
                await process.WaitForExitAsync(token).ConfigureAwait(false);

                lock (_stateLock)
                {
                    if (ReferenceEquals(_currentProcess, process))
                        _currentProcess = null;
                }

                long ranMs = Environment.TickCount64 - startTicks;
                if (!receivedHeader && ranMs < 4000 && profileIndex < ArgumentProfiles.Length - 1)
                {
                    profileIndex++;
                    continue;
                }

                if (!token.IsCancellationRequested)
                {
                    SetError(string.IsNullOrWhiteSpace(lastErrorLine)
                        ? LocalizationService.Format(LocalizationService.Current.PresentMonExitedFormat, process.ExitCode)
                        : lastErrorLine);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                SetError(LocalizationService.Format(LocalizationService.Current.PresentMonErrorFormat, ex.Message));
            }

            try
            {
                await Task.Delay(3000, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void SetError(string message)
    {
        lock (_stateLock)
        {
            if (_enabled && !_disposed)
            {
                _status = PresentMonStatus.Error;
                _detailMessage = message;
            }
        }
    }

    private static bool TryParseHeader(string headerLine, out CsvColumnMap? map)
    {
        map = null;
        string[] columns = SplitCsvLine(headerLine);
        if (columns.Length < 3)
            return false;

        int appIdx = -1;
        int pidIdx = -1;
        int frameTimeIdx = -1;
        int msBetweenPresentsIdx = -1;
        int msDisplayChangeIdx = -1;

        for (int i = 0; i < columns.Length; i++)
        {
            string col = columns[i].Trim().TrimStart('\uFEFF');
            if (col.Equals("Application", StringComparison.OrdinalIgnoreCase))
                appIdx = i;
            else if (col.Equals("ProcessID", StringComparison.OrdinalIgnoreCase))
                pidIdx = i;
            else if (col.Equals("FrameTime", StringComparison.OrdinalIgnoreCase))
                frameTimeIdx = i;
            else if (col.Equals("MsBetweenPresents", StringComparison.OrdinalIgnoreCase))
                msBetweenPresentsIdx = i;
            else if (col.Equals("MsBetweenDisplayChange", StringComparison.OrdinalIgnoreCase))
                msDisplayChangeIdx = i;
        }

        if (pidIdx < 0 || (frameTimeIdx < 0 && msBetweenPresentsIdx < 0 && msDisplayChangeIdx < 0))
            return false;

        map = new CsvColumnMap(appIdx, pidIdx, frameTimeIdx, msBetweenPresentsIdx, msDisplayChangeIdx);
        return true;
    }

    private void ProcessCsvRow(string line, CsvColumnMap map)
    {
        string[] fields = SplitCsvLine(line);
        if (map.PidIndex >= fields.Length)
            return;

        if (!uint.TryParse(fields[map.PidIndex].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out uint pid) || pid == 0)
            return;

        if (pid == _ownPid)
            return;

        string appName = map.AppIndex >= 0 && map.AppIndex < fields.Length
            ? fields[map.AppIndex].Trim()
            : string.Empty;

        if (!string.IsNullOrEmpty(appName) && IgnoredProcesses.Contains(appName))
            return;

        double frameTimeMs = ReadBestFrameTimeMs(fields, map);
        if (frameTimeMs is <= 0.1 or >= 10000.0)
            return;

        long nowMs = Environment.TickCount64;
        lock (_framesLock)
        {
            if (!_processFrames.TryGetValue(pid, out var buffer))
            {
                buffer = new ProcessFrameBuffer();
                _processFrames[pid] = buffer;
            }

            buffer.Add(nowMs, frameTimeMs);
            PruneOldProcesses(nowMs);
        }
    }

    private static double ReadBestFrameTimeMs(string[] fields, CsvColumnMap map)
    {
        if (TryReadPositiveDouble(fields, map.FrameTimeIndex, out double frameTime))
            return frameTime;
        if (TryReadPositiveDouble(fields, map.MsBetweenPresentsIndex, out double betweenPresents))
            return betweenPresents;
        if (TryReadPositiveDouble(fields, map.MsDisplayChangeIndex, out double displayChange))
            return displayChange;
        return 0;
    }

    private static bool TryReadPositiveDouble(string[] fields, int index, out double value)
    {
        value = 0;
        if (index < 0 || index >= fields.Length)
            return false;

        return double.TryParse(fields[index].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
               && value > 0.1
               && double.IsFinite(value);
    }

    private double? ComputeCurrentFps()
    {
        long nowMs = Environment.TickCount64;
        uint foregroundPid = NativeMethods.GetForegroundProcessId();

        lock (_framesLock)
        {
            PruneOldProcesses(nowMs);

            if (foregroundPid != 0 && _processFrames.TryGetValue(foregroundPid, out var fgBuffer))
            {
                return fgBuffer.CalculateFps(nowMs);
            }

            // If user focused MiniOSD settings itself, keep showing the most recently active 3D app/game.
            if (foregroundPid == _ownPid)
            {
                ProcessFrameBuffer? latest = null;
                long latestTick = 0;
                foreach (var buffer in _processFrames.Values)
                {
                    if (buffer.LastSampleMs > latestTick && nowMs - buffer.LastSampleMs <= ActiveProcessTimeoutMs)
                    {
                        latestTick = buffer.LastSampleMs;
                        latest = buffer;
                    }
                }

                return latest?.CalculateFps(nowMs);
            }

            return null;
        }
    }

    private void PruneOldProcesses(long nowMs)
    {
        List<uint>? toRemove = null;
        foreach (var (pid, buffer) in _processFrames)
        {
            if (nowMs - buffer.LastSampleMs > ActiveProcessTimeoutMs)
            {
                toRemove ??= [];
                toRemove.Add(pid);
            }
        }

        if (toRemove is null)
            return;

        foreach (uint pid in toRemove)
            _processFrames.Remove(pid);
    }

    private static string[] SplitCsvLine(string line)
    {
        if (!line.Contains('"'))
            return line.Split(',');

        var result = new List<string>();
        bool inQuotes = false;
        int start = 0;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(line.Substring(start, i - start).Trim('"'));
                start = i + 1;
            }
        }

        result.Add(line.Substring(start).Trim('"'));
        return [.. result];
    }

    public void Dispose()
    {
        lock (_stateLock)
        {
            if (_disposed)
                return;

            _disposed = true;
            _enabled = false;
            StopLoopLocked(PresentMonStatus.Disabled, null);
        }
    }

    private sealed record CsvColumnMap(
        int AppIndex,
        int PidIndex,
        int FrameTimeIndex,
        int MsBetweenPresentsIndex,
        int MsDisplayChangeIndex);

    private sealed class ProcessFrameBuffer
    {
        private readonly Queue<(long TimestampMs, double FrameTimeMs)> _samples = new();
        public long LastSampleMs { get; private set; }

        public void Add(long timestampMs, double frameTimeMs)
        {
            _samples.Enqueue((timestampMs, frameTimeMs));
            LastSampleMs = timestampMs;

            while (_samples.Count > 1000 || (_samples.Count > 0 && timestampMs - _samples.Peek().TimestampMs > ActiveProcessTimeoutMs))
                _samples.Dequeue();
        }

        public double? CalculateFps(long nowMs)
        {
            while (_samples.Count > 0 && nowMs - _samples.Peek().TimestampMs > ActiveProcessTimeoutMs)
                _samples.Dequeue();

            if (_samples.Count == 0 || nowMs - LastSampleMs > ActiveProcessTimeoutMs)
                return null;

            double sumMs = 0;
            int count = 0;
            foreach (var (ts, ft) in _samples)
            {
                if (nowMs - ts <= FrameWindowMs)
                {
                    sumMs += ft;
                    count++;
                }
            }

            if (count == 0)
            {
                foreach (var (_, ft) in _samples)
                {
                    sumMs += ft;
                    count++;
                }
            }

            return count > 0 && sumMs > 0 ? 1000.0 * count / sumMs : null;
        }
    }
}
