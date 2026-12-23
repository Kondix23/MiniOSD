using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using LibreHardwareMonitor.PawnIo;
using Microsoft.Win32;

namespace MiniOSD.Services;

internal sealed record InstallOptions(
    string InstallDirectory,
    bool CreateDesktopShortcut,
    bool CreateStartMenuShortcut,
    bool EnableAutostart);

internal sealed record InstallProgress(int Percent, string StatusMessage, int CompletedStepIndex);

internal sealed record InstallResult(
    bool Success,
    string InstalledExePath,
    bool PawnIoInstalledNow,
    bool NeedsReboot,
    int? PawnIoExitCode,
    string? ErrorMessage);

internal static class InstallerService
{
    public static string AppVersion =>
        Assembly.GetExecutingAssembly().GetName().Version is { } v
            ? $"{v.Major}.{v.Minor}.{v.Build}"
            : "1.3.0";
    public const string AppDisplayName = "MiniOSD";
    public const string AppPublisher = "MiniOSD (Open Source)";
    public const string UninstallRegistryKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\MiniOSD";
    private const string LegacyTaskName = "MiniOSD";

    private static readonly (string ResourceName, string RelativePath)[] EmbeddedFiles =
    [
        ("MiniOSD.InstallerPayload.PresentMon.exe", "PresentMon.exe"),
        ("MiniOSD.InstallerPayload.CZYTAJ_TO.txt", "CZYTAJ_TO.txt"),
        ("MiniOSD.InstallerPayload.THIRD-PARTY-NOTICES.md", "THIRD-PARTY-NOTICES.md"),
        ("MiniOSD.InstallerPayload.LICENSE", @"licenses\MiniOSD-LICENSE.txt"),
        ("MiniOSD.InstallerPayload.DotNet-MIT.txt", @"licenses\DotNet-MIT.txt"),
        ("MiniOSD.InstallerPayload.HidSharp-Apache-2.0.txt", @"licenses\HidSharp-Apache-2.0.txt"),
        ("MiniOSD.InstallerPayload.MPL-2.0.txt", @"licenses\MPL-2.0.txt"),
        ("MiniOSD.InstallerPayload.PresentMon-MIT.txt", @"licenses\PresentMon-MIT.txt"),
        ("MiniOSD.InstallerPayload.GPL-2.0.txt", @"licenses\GPL-2.0.txt")
    ];

    private const string PawnIoResourceName = "MiniOSD.InstallerPayload.PawnIO_setup.exe";

    public static string DefaultInstallDirectory
    {
        get
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(UninstallRegistryKeyPath);
                if (key?.GetValue("InstallLocation") is string existing &&
                    IsSafeInstallDirectory(existing))
                {
                    return existing.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                }
            }
            catch
            {
                // Fall back to Program Files.
            }

            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "MiniOSD");
        }
    }

    public static bool IsSetupFilename()
    {
        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath))
            return false;

        string name = Path.GetFileNameWithoutExtension(exePath);
        return name.StartsWith("MiniOSD-Setup", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPawnIoInstalled()
    {
        try
        {
            if (PawnIo.IsInstalled)
                return true;
        }
        catch
        {
            // Fall through to registry/file probe.
        }

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO");
            if (key is not null)
                return true;

            string dllPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "PawnIO",
                "PawnIOLib.dll");
            return File.Exists(dllPath);
        }
        catch
        {
            return false;
        }
    }

    public static bool HasEmbeddedPayload()
    {
        var asm = Assembly.GetExecutingAssembly();
        return asm.GetManifestResourceInfo("MiniOSD.InstallerPayload.PresentMon.exe") is not null
               && asm.GetManifestResourceInfo(PawnIoResourceName) is not null;
    }

    public static async Task<InstallResult> InstallAsync(
        InstallOptions options,
        SetupStrings strings,
        IProgress<InstallProgress> progress)
    {
        string targetDir = options.InstallDirectory.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!IsSafeInstallDirectory(targetDir))
            return new InstallResult(false, string.Empty, false, false, null, strings.ErrorInvalidFolder);

        string targetExe = Path.Combine(targetDir, "MiniOSD.exe");

        try
        {
            // Step 0: Stop any existing MiniOSD / PresentMon instances (excluding ourselves).
            progress.Report(new InstallProgress(10, strings.StepClosingOld, 0));
            await Task.Run(StopOtherInstances);

            // Step 1: Copy ourselves as MiniOSD.exe into the install folder.
            progress.Report(new InstallProgress(28, strings.StepCopyingApp, 1));
            string? selfPath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(selfPath) || !File.Exists(selfPath))
                return new InstallResult(false, string.Empty, false, false, null, "Could not locate current installer executable.");

            Directory.CreateDirectory(targetDir);
            if (!PathsEqual(selfPath, targetExe))
            {
                await CopyFileWithRetryAsync(selfPath, targetExe);
            }

            // Step 2: Extract bundled PresentMon.exe, docs, and license files.
            progress.Report(new InstallProgress(48, strings.StepExtractingFiles, 2));
            await Task.Run(() => ExtractBundledFiles(targetDir, strings));

            // Step 3: Silently install PawnIO 2.2.0 only if missing.
            bool pawnIoInstalledNow = false;
            bool needsReboot = false;
            int? pawnIoExitCode = null;

            if (!IsPawnIoInstalled())
            {
                progress.Report(new InstallProgress(65, strings.StepInstallingPawnIo, 3));
                var (exitCode, launched) = await Task.Run(() => InstallPawnIoSilently(strings));
                if (launched)
                {
                    pawnIoExitCode = exitCode;
                    if (exitCode == 3010)
                    {
                        pawnIoInstalledNow = true;
                        needsReboot = true;
                    }
                    else if (exitCode == 0)
                    {
                        pawnIoInstalledNow = true;
                    }
                }
            }
            else
            {
                progress.Report(new InstallProgress(72, strings.StepPawnIoSkipped, 3));
            }

            // Step 4: Create requested shortcuts.
            progress.Report(new InstallProgress(84, strings.StepShortcuts, 4));
            await Task.Run(() =>
            {
                if (options.CreateDesktopShortcut)
                {
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    CreateShortcut(Path.Combine(desktop, "MiniOSD.lnk"), targetExe, targetDir, "MiniOSD — performance overlay");
                }

                if (options.CreateStartMenuShortcut)
                {
                    string programs = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
                    CreateShortcut(Path.Combine(programs, "MiniOSD.lnk"), targetExe, targetDir, "MiniOSD — performance overlay");
                }
            });

            // Step 5: Register Windows Uninstall entry (Settings -> Installed apps).
            progress.Report(new InstallProgress(92, strings.StepRegistering, 5));
            await Task.Run(() => RegisterUninstallEntry(targetDir, targetExe));

            // Step 6: Optional Task Scheduler autostart.
            if (options.EnableAutostart)
            {
                progress.Report(new InstallProgress(97, strings.StepAutostart, 6));
                _ = await Task.Run(() => CreateAutostartTask(targetExe));
            }

            progress.Report(new InstallProgress(100, strings.DoneTitle, 7));
            return new InstallResult(true, targetExe, pawnIoInstalledNow, needsReboot, pawnIoExitCode, null);
        }
        catch (Exception ex)
        {
            return new InstallResult(false, targetExe, false, false, null, ex.Message);
        }
    }

    public static async Task UninstallAsync(bool removeSettings)
    {
        await Task.Run(() =>
        {
            StopOtherInstances();
            DeleteAutostartTask();

            string desktopLink = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "MiniOSD.lnk");
            string commonDesktopLink = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                "MiniOSD.lnk");
            string startMenuLink = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                "MiniOSD.lnk");

            TryDeleteFile(desktopLink);
            TryDeleteFile(commonDesktopLink);
            TryDeleteFile(startMenuLink);

            try
            {
                Registry.LocalMachine.DeleteSubKeyTree(UninstallRegistryKeyPath, throwOnMissingSubKey: false);
            }
            catch
            {
                // Ignore if already removed.
            }

            string installDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (removeSettings)
            {
                TryDeleteFile(Path.Combine(installDir, "settings.json"));
                TryDeleteFile(Path.Combine(installDir, "settings.json.tmp"));
            }

            ScheduleSelfDirectoryCleanup(installDir, removeSettings);
        });
    }

    private static void ExtractBundledFiles(string targetDir, SetupStrings strings)
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var (resourceName, relativePath) in EmbeddedFiles)
        {
            using Stream? stream = asm.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                // Fallback when running from an unpacked dev build that already sits beside PresentMon.exe.
                string sibling = Path.Combine(AppContext.BaseDirectory, relativePath);
                if (File.Exists(sibling))
                {
                    string dst = Path.Combine(targetDir, relativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                    if (!PathsEqual(sibling, dst))
                        File.Copy(sibling, dst, overwrite: true);
                    continue;
                }

                throw new FileNotFoundException(string.Format(strings.ErrorMissingPayload, relativePath));
            }

            string destPath = Path.Combine(targetDir, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            using var fs = File.Create(destPath);
            stream.CopyTo(fs);
        }
    }

    private static (int ExitCode, bool Launched) InstallPawnIoSilently(SetupStrings strings)
    {
        var asm = Assembly.GetExecutingAssembly();
        using Stream? stream = asm.GetManifestResourceStream(PawnIoResourceName);
        if (stream is null)
            throw new FileNotFoundException(string.Format(strings.ErrorMissingPayload, "PawnIO_setup.exe"));

        string tempPath = Path.Combine(Path.GetTempPath(), $"MiniOSD_PawnIO_{Guid.NewGuid():N}.exe");
        try
        {
            using (var fs = File.Create(tempPath))
                stream.CopyTo(fs);

            var psi = new ProcessStartInfo(tempPath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            psi.ArgumentList.Add("-install");
            psi.ArgumentList.Add("-silent");

            using var process = Process.Start(psi);
            if (process is null)
                return (-1, false);

            if (!process.WaitForExit(120_000))
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                return (-2, true);
            }

            return (process.ExitCode, true);
        }
        finally
        {
            TryDeleteFile(tempPath);
        }
    }

    private static void StopOtherInstances()
    {
        int selfPid = Environment.ProcessId;
        foreach (string procName in new[] { "MiniOSD", "PresentMon" })
        {
            Process[] procs;
            try { procs = Process.GetProcessesByName(procName); }
            catch { continue; }

            foreach (var proc in procs)
            {
                try
                {
                    if (proc.Id == selfPid)
                        continue;

                    if (!proc.HasExited)
                    {
                        proc.Kill(entireProcessTree: true);
                        proc.WaitForExit(3000);
                    }
                }
                catch
                {
                    // Process may have exited concurrently.
                }
                finally
                {
                    proc.Dispose();
                }
            }
        }
    }

    private static async Task CopyFileWithRetryAsync(string source, string destination)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                File.Copy(source, destination, overwrite: true);
                return;
            }
            catch (IOException) when (attempt < 5)
            {
                await Task.Delay(350);
            }
        }

        File.Copy(source, destination, overwrite: true);
    }

    private static void RegisterUninstallEntry(string installDir, string exePath)
    {
        long approxKb = 0;
        try
        {
            if (File.Exists(exePath))
                approxKb += new FileInfo(exePath).Length / 1024;
            string pmPath = Path.Combine(installDir, "PresentMon.exe");
            if (File.Exists(pmPath))
                approxKb += new FileInfo(pmPath).Length / 1024;
        }
        catch
        {
            approxKb = 60_000;
        }

        using var key = Registry.LocalMachine.CreateSubKey(UninstallRegistryKeyPath, writable: true);
        key.SetValue("DisplayName", AppDisplayName, RegistryValueKind.String);
        key.SetValue("DisplayVersion", AppVersion, RegistryValueKind.String);
        key.SetValue("Publisher", AppPublisher, RegistryValueKind.String);
        key.SetValue("DisplayIcon", $"\"{exePath}\",0", RegistryValueKind.String);
        key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
        key.SetValue("UninstallString", $"\"{exePath}\" --uninstall", RegistryValueKind.String);
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        key.SetValue("EstimatedSize", (int)Math.Clamp(approxKb, 1, int.MaxValue), RegistryValueKind.DWord);
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description)
    {
        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
            return;

        object? shell = Activator.CreateInstance(shellType);
        if (shell is null)
            return;

        try
        {
            object? shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                null,
                shell,
                [shortcutPath]);

            if (shortcut is null)
                return;

            try
            {
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, [targetPath]);
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, [workingDir]);
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, [description]);
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, [$"{targetPath},0"]);
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (Marshal.IsComObject(shortcut))
                    Marshal.ReleaseComObject(shortcut);
            }
        }
        finally
        {
            if (Marshal.IsComObject(shell))
                Marshal.ReleaseComObject(shell);
        }
    }

    private static bool CreateAutostartTask(string exePath)
    {
        try
        {
            string schtasks = Path.Combine(Environment.SystemDirectory, "schtasks.exe");
            var psi = new ProcessStartInfo(schtasks)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            psi.ArgumentList.Add("/create");
            psi.ArgumentList.Add("/tn");
            psi.ArgumentList.Add(LegacyTaskName);
            psi.ArgumentList.Add("/tr");
            psi.ArgumentList.Add($"\"{exePath}\"");
            psi.ArgumentList.Add("/sc");
            psi.ArgumentList.Add("onlogon");
            psi.ArgumentList.Add("/rl");
            psi.ArgumentList.Add("highest");
            psi.ArgumentList.Add("/it");
            psi.ArgumentList.Add("/f");

            using var p = Process.Start(psi);
            if (p is null) return false;
            _ = p.StandardOutput.ReadToEndAsync();
            _ = p.StandardError.ReadToEndAsync();
            return p.WaitForExit(5000) && p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static void DeleteAutostartTask()
    {
        try
        {
            string schtasks = Path.Combine(Environment.SystemDirectory, "schtasks.exe");
            var psi = new ProcessStartInfo(schtasks)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            psi.ArgumentList.Add("/delete");
            psi.ArgumentList.Add("/tn");
            psi.ArgumentList.Add(LegacyTaskName);
            psi.ArgumentList.Add("/f");

            using var p = Process.Start(psi);
            if (p is null) return;
            _ = p.StandardOutput.ReadToEndAsync();
            _ = p.StandardError.ReadToEndAsync();
            p.WaitForExit(5000);
        }
        catch
        {
            // Ignore cleanup failure.
        }
    }

    private static void ScheduleSelfDirectoryCleanup(string installDir, bool removeSettings)
    {
        if (!IsSafeInstallDirectory(installDir))
            return;

        string exePath = Path.Combine(installDir, "MiniOSD.exe");
        if (!File.Exists(exePath))
            return;

        // Clean everything safely after this process exits (only delete folder if empty when preserving settings).
        string cmdExe = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        string script = removeSettings
            ? $"ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"{installDir}\""
            : $"ping 127.0.0.1 -n 3 > nul & del /f /q \"{exePath}\" \"{Path.Combine(installDir, "PresentMon.exe")}\" \"{Path.Combine(installDir, "CZYTAJ_TO.txt")}\" \"{Path.Combine(installDir, "THIRD-PARTY-NOTICES.md")}\" & rmdir /s /q \"{Path.Combine(installDir, "licenses")}\" & rmdir \"{installDir}\"";

        try
        {
            var psi = new ProcessStartInfo(cmdExe)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetTempPath(),
                Arguments = $"/c {script}"
            };
            _ = Process.Start(psi);
        }
        catch
        {
            // Best-effort cleanup.
        }
    }

    private static bool IsSafeInstallDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length < 10)
            return false;

        try
        {
            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string? root = Path.GetPathRoot(full)?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return !string.IsNullOrWhiteSpace(root) &&
                   !string.Equals(full, root, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static bool PathsEqual(string a, string b)
    {
        try
        {
            return string.Equals(
                Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Best-effort deletion.
        }
    }
}
