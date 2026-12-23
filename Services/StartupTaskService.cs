using System.Diagnostics;
using System.IO;

namespace MiniOSD.Services;

public static class StartupTaskService
{
    private const string TaskName = "MiniOSD";

    private static string SchtasksPath => Path.Combine(Environment.SystemDirectory, "schtasks.exe");

    public static bool IsTaskRegistered()
    {
        try
        {
            var psi = CreateSchtasksStartInfo();
            psi.ArgumentList.Add("/query");
            psi.ArgumentList.Add("/tn");
            psi.ArgumentList.Add(TaskName);

            var (exitCode, _, _, timedOut) = ExecuteSchtasks(psi, timeoutMs: 3000);
            return !timedOut && exitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public static (bool Success, string? ErrorMessage) Sync(bool enable, bool startMinimized)
    {
        return enable ? CreateOrUpdate(startMinimized) : Delete();
    }

    private static (bool Success, string? ErrorMessage) CreateOrUpdate(bool startMinimized)
    {
        try
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
                return (false, LocalizationService.Current.ErrorResolveExePath);

            string taskAction = startMinimized
                ? $"\"{exePath}\" --minimized"
                : $"\"{exePath}\"";

            var psi = CreateSchtasksStartInfo();
            psi.ArgumentList.Add("/create");
            psi.ArgumentList.Add("/tn");
            psi.ArgumentList.Add(TaskName);
            psi.ArgumentList.Add("/tr");
            psi.ArgumentList.Add(taskAction);
            psi.ArgumentList.Add("/sc");
            psi.ArgumentList.Add("onlogon");
            psi.ArgumentList.Add("/rl");
            psi.ArgumentList.Add("highest");
            psi.ArgumentList.Add("/it");
            psi.ArgumentList.Add("/f");

            return RunSchtasks(psi);
        }
        catch (Exception ex)
        {
            return (false, LocalizationService.Format(LocalizationService.Current.ErrorTaskConfigFormat, ex.Message));
        }
    }

    private static (bool Success, string? ErrorMessage) Delete()
    {
        try
        {
            var psi = CreateSchtasksStartInfo();
            psi.ArgumentList.Add("/delete");
            psi.ArgumentList.Add("/tn");
            psi.ArgumentList.Add(TaskName);
            psi.ArgumentList.Add("/f");

            var result = RunSchtasks(psi);
            // If the task doesn't already exist, deleting it is effectively a success.
            if (!result.Success && !IsTaskRegistered())
                return (true, null);

            return result;
        }
        catch (Exception ex)
        {
            return (false, LocalizationService.Format(LocalizationService.Current.ErrorTaskDeleteFormat, ex.Message));
        }
    }

    private static ProcessStartInfo CreateSchtasksStartInfo() => new(SchtasksPath)
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };

    private static (bool Success, string? ErrorMessage) RunSchtasks(ProcessStartInfo psi)
    {
        var (exitCode, stdout, stderr, timedOut) = ExecuteSchtasks(psi, timeoutMs: 5000);
        if (exitCode is null && !timedOut)
            return (false, LocalizationService.Current.ErrorStartSchtasks);

        if (timedOut)
            return (false, LocalizationService.Format(LocalizationService.Current.ErrorSchtasksExitCodeFormat, -1));

        if (exitCode == 0)
            return (true, null);

        string details = !string.IsNullOrWhiteSpace(stderr) ? stderr.Trim() : stdout.Trim();
        return (false, string.IsNullOrWhiteSpace(details)
            ? LocalizationService.Format(LocalizationService.Current.ErrorSchtasksExitCodeFormat, exitCode ?? -1)
            : details);
    }

    private static (int? ExitCode, string Stdout, string Stderr, bool TimedOut) ExecuteSchtasks(ProcessStartInfo psi, int timeoutMs)
    {
        using var process = Process.Start(psi);
        if (process is null)
            return (null, string.Empty, string.Empty, false);

        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(timeoutMs))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Ignore if process exited between timeout and Kill.
            }

            return (null, string.Empty, string.Empty, true);
        }

        Task.WaitAll([stdoutTask, stderrTask], millisecondsTimeout: 1000);
        string stdout = stdoutTask.IsCompletedSuccessfully ? stdoutTask.Result : string.Empty;
        string stderr = stderrTask.IsCompletedSuccessfully ? stderrTask.Result : string.Empty;
        return (process.ExitCode, stdout, stderr, false);
    }
}
