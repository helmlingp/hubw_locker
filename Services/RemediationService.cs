using System.Diagnostics;
using System.Net.NetworkInformation;
using System.ServiceProcess;
using hubw_locker.ViewModels;

namespace hubw_locker.Services;

/// <summary>
/// Executes a single remediation task action and updates its Status accordingly.
///
/// Supported action names (case-insensitive):
///   RunExecutable    — runs Executable with Argument
///   RunPowerShell    — runs a PowerShell command string via powershell.exe
///   DisconnectVPN    — calls VpnDisconnectService for all known clients
///   RunWindowsUpdate — runs UsoClient: StartScan → StartDownload → StartInstall
///   OpenUrl          — opens Argument as a URL in the default browser
///   OpenHubW         — opens Intelligent Hub using the wsone:// URI scheme
///   TestNetwork      — pings hosts listed (comma-separated) in Argument
///   RestartDevice    — schedules an immediate restart via shutdown.exe /r /t 30
///   RestartService   — stops and starts a Windows service named in Argument
/// </summary>
public static class RemediationService
{
    public static async Task ExecuteAsync(RemediationTask task)
    {
        switch (task.Action.Trim().ToUpperInvariant())
        {
            case "RUNEXECUTABLE":
                await RunProcessAsync(task.Executable, task.Argument, task);
                break;

            case "RUNPOWERSHELL":
                await RunProcessAsync(
                    "powershell.exe",
                    $"-NoProfile -ExecutionPolicy Bypass -Command \"{task.Argument}\"",
                    task);
                break;

            case "DISCONNECTVPN":
                await DisconnectVpnAsync(task);
                break;

            case "RUNWINDOWSUPDATE":
                await RunWindowsUpdateAsync(task);
                break;

            case "OPENURL":
                OpenUrl(task.Argument, task);
                break;

            case "OPENHUBW":
                OpenHubW(task);
                break;

            case "TESTNETWORK":
                await TestNetworkAsync(task);
                break;

            case "RESTARTDEVICE":
                RestartDevice(task);
                break;

            // ── Legacy / backwards-compat aliases ──────────────────────────

            case "RESTARTSERVICE":
                await RestartServiceAsync(task.Argument, task);
                break;

            default:
                // Fallback: if Executable is provided treat as RunExecutable
                if (!string.IsNullOrWhiteSpace(task.Executable))
                    await RunProcessAsync(task.Executable, task.Argument, task);
                else
                    task.Status = "Skipped (no action)";
                break;
        }
    }

    // ── Action implementations ──────────────────────────────────────────────

    /// <summary>Runs an arbitrary executable and waits for exit.</summary>
    private static async Task RunProcessAsync(string fileName, string arguments, RemediationTask task)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            task.Status = "Failed (no executable specified)";
            return;
        }

        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        var result = await ProcessService.RunAsync(psi);
        if (!result.Started)
        {
            task.Status = "Failed (could not start)";
            return;
        }

        task.Status = result.ExitCode == 0 ? "Completed" : $"Failed (exit {result.ExitCode})";
    }

    /// <summary>Disconnects all known VPN clients via VpnDisconnectService.</summary>
    private static async Task DisconnectVpnAsync(RemediationTask task)
    {
        var results = await VpnDisconnectService.DisconnectAllKnownClientsAsync();
        var failed = results.Where(r => !r.Succeeded).ToList();

        if (failed.Count == 0)
            task.Status = "Completed";
        else
            task.Status = $"Failed ({string.Join(", ", failed.Select(r => r.ClientName))})";
    }

    /// <summary>
    /// Triggers a full Windows Update cycle using the Windows Update Agent COM API (wuapi.dll).
    /// Uses late-bound dynamic COM dispatch — no assembly reference required.
    /// Runs synchronously on a background thread: Scan → Download → Install.
    /// Status is updated as each stage completes.
    /// </summary>
    private static Task RunWindowsUpdateAsync(RemediationTask task)
    {
        var tcs = new TaskCompletionSource();

        var thread = new Thread(() =>
        {
            try
            {
                var sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session")
                    ?? throw new InvalidOperationException("Windows Update Agent (wuapi.dll) not found.");

                dynamic session = Activator.CreateInstance(sessionType)!;

                // ── 1. Scan ────────────────────────────────────────────────
                task.Status = "Scanning…";
                dynamic searcher = session.CreateUpdateSearcher();
                dynamic searchResult = searcher.Search("IsInstalled=0 and Type='Software'");
                dynamic updates = searchResult.Updates;

                if (updates.Count == 0)
                {
                    task.Status = "Up to date";
                    tcs.SetResult();
                    return;
                }

                // ── 2. Download ────────────────────────────────────────────
                task.Status = $"Downloading {updates.Count} update(s)…";
                dynamic downloader = session.CreateUpdateDownloader();
                downloader.Updates = updates;
                downloader.Download();

                // ── 3. Install ─────────────────────────────────────────────
                task.Status = $"Installing {updates.Count} update(s)…";
                dynamic installer = session.CreateUpdateInstaller();
                installer.Updates = updates;
                dynamic installResult = installer.Install();

                task.Status = installResult.RebootRequired
                    ? "Completed (reboot required)"
                    : "Completed";
            }
            catch (Exception ex)
            {
                task.Status = $"Failed: {ex.Message}";
                Debug.WriteLine($"RunWindowsUpdate failed: {ex}");
                tcs.SetException(ex);
                return;
            }
            tcs.SetResult();
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        return tcs.Task;

        // ── Option 3 fallback: fire-and-forget via UsoClient ───────────────
        // Uncomment below (and comment out the Task.Run block above) if the
        // WUA COM API is unavailable or causes issues. Note: UsoClient exits
        // immediately — it triggers the update service asynchronously and
        // does not block until completion.
        //
        // task.Status = "Triggered (running in background)";
        // var psi = new ProcessStartInfo
        // {
        //     FileName = "UsoClient.exe",
        //     Arguments = "StartScan",
        //     UseShellExecute = false,
        //     CreateNoWindow = true,
        // };
        // var process = Process.Start(psi);
        // if (process is not null) await process.WaitForExitAsync();
    }

    /// <summary>Opens a URL in the default browser.</summary>
    private static void OpenUrl(string url, RemediationTask task)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            task.Status = "Failed (no URL specified)";
            return;
        }

        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        task.Status = "Opened";
    }

    /// <summary>
    /// Opens Intelligent Hub using its registered URI scheme.
    /// Argument (optional): path/query appended after ws1winhub:// — defaults to empty (opens home).
    /// </summary>
    private static void OpenHubW(RemediationTask task)
    {
        var path = string.IsNullOrWhiteSpace(task.Argument) ? string.Empty : task.Argument.TrimStart('/');
        var uri = $"ms-settings:windowsupdate://{path}";
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        task.Status = "Opened";
    }

    /// <summary>
    /// Pings one or more hosts listed (comma-separated) in Argument.
    /// Reports per-host pass/fail in Status.
    /// </summary>
    private static async Task TestNetworkAsync(RemediationTask task)
    {
        var hosts = (task.Argument ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (hosts.Length == 0)
        {
            task.Status = "Failed (no hosts specified)";
            return;
        }

        var results = new List<string>();
        bool anyFailed = false;

        foreach (var host in hosts)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(host, timeout: 3000);
                if (reply.Status == IPStatus.Success)
                {
                    results.Add($"{host} ✓");
                }
                else
                {
                    results.Add($"{host} ✗ ({reply.Status})");
                    anyFailed = true;
                }
            }
            catch (Exception ex)
            {
                results.Add($"{host} ✗ ({ex.Message})");
                anyFailed = true;
            }
        }

        task.Status = anyFailed
            ? $"Failed: {string.Join(", ", results)}"
            : "Completed";
    }

    /// <summary>Schedules an immediate device restart via shutdown.exe.</summary>
    private static void RestartDevice(RemediationTask task)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "shutdown.exe",
                Arguments = "/r /t 30 /c \"Device restart requested by compliance remediation.\"",
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            task.Status = "Restarting in 30 seconds…";
        }
        catch (Exception ex)
        {
            task.Status = $"Failed: {ex.Message}";
            Debug.WriteLine($"RestartDevice failed: {ex}");
        }
    }

    /// <summary>Stops and restarts a Windows service by name.</summary>
    private static async Task RestartServiceAsync(string serviceName, RemediationTask task)
    {
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            task.Status = "Failed (no service name specified)";
            return;
        }

        await Task.Run(() =>
        {
            try
            {
                using var sc = new ServiceController(serviceName);
                if (sc.Status != ServiceControllerStatus.Stopped)
                {
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                }
                sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
                task.Status = "Completed";
            }
            catch (Exception ex)
            {
                task.Status = $"Failed: {ex.Message}";
                Debug.WriteLine($"RestartService '{serviceName}' failed: {ex}");
            }
        });
    }
}
