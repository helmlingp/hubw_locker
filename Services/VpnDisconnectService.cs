using System.Diagnostics;
using System.ServiceProcess;

namespace hubw_locker.Services;

public static class VpnDisconnectService
{
    public sealed record VpnDisconnectResult(string ClientName, bool Succeeded, string Message);

    private static readonly Dictionary<string, Func<CancellationToken, Task<VpnDisconnectResult>>> Disconnectors =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Cisco AnyConnect"] = DisconnectCiscoAnyConnectAsync,
            ["PaloAlto Global Protect"] = DisconnectGlobalProtectAsync,
        };

    public static void RegisterVpnClient(string clientName, Func<CancellationToken, Task<VpnDisconnectResult>> disconnectClient)
    {
        if (string.IsNullOrWhiteSpace(clientName))
        {
            throw new ArgumentException("Client name is required.", nameof(clientName));
        }

        Disconnectors[clientName] = disconnectClient ?? throw new ArgumentNullException(nameof(disconnectClient));
    }

    public static async Task<IReadOnlyList<VpnDisconnectResult>> DisconnectAllKnownClientsAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<VpnDisconnectResult>(Disconnectors.Count);

        foreach (var disconnector in Disconnectors.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                results.Add(await disconnector(cancellationToken));
            }
            catch (Exception ex)
            {
                results.Add(new VpnDisconnectResult("Unknown VPN client", false, ex.Message));
            }
        }

        return results;
    }

    private static Task<VpnDisconnectResult> DisconnectCiscoAnyConnectAsync(CancellationToken cancellationToken)
    {
        var cliCandidates = new[]
        {
            @"C:\Program Files (x86)\Cisco\Cisco AnyConnect Secure Mobility Client\vpncli.exe",
            @"C:\Program Files\Cisco\Cisco AnyConnect Secure Mobility Client\vpncli.exe",
            "vpncli.exe",
        };

        var processNames = new[] { "vpnui", "vpncli", "vpnagent", "acvpnagent" };
        var serviceNames = new[] { "vpnagent", "acvpnagent" };

        return DisconnectWithFallbackAsync("Cisco AnyConnect", cliCandidates, "disconnect", processNames, serviceNames, cancellationToken);
    }

    private static Task<VpnDisconnectResult> DisconnectGlobalProtectAsync(CancellationToken cancellationToken)
    {
        var cliCandidates = new[]
        {
            @"C:\Program Files\Palo Alto Networks\GlobalProtect\PanGPA.exe",
            @"C:\Program Files\Palo Alto Networks\GlobalProtect\GlobalProtect.exe",
            "PanGPA.exe",
            "GlobalProtect.exe",
        };

        var processNames = new[] { "PanGPA", "PanGPS", "GlobalProtect", "PanGpHip" };
        var serviceNames = new[] { "PanGPS" };

        return DisconnectWithFallbackAsync("PaloAlto Global Protect", cliCandidates, "disconnect", processNames, serviceNames, cancellationToken);
    }

    private static async Task<VpnDisconnectResult> DisconnectWithFallbackAsync(
        string clientName,
        IReadOnlyList<string> executableCandidates,
        string arguments,
        IReadOnlyList<string> processNames,
        IReadOnlyList<string> serviceNames,
        CancellationToken cancellationToken)
    {
        var cliResult = await DisconnectByExecutableAsync(clientName, executableCandidates, arguments, cancellationToken);
        if (cliResult.Succeeded)
        {
            return cliResult;
        }

        var stoppedProcesses = StopProcesses(processNames);
        var stoppedServices = StopServices(serviceNames);

        if (stoppedProcesses.Count > 0 || stoppedServices.Count > 0)
        {
            var details = $"CLI disconnect unavailable/failed. Stopped processes: {FormatList(stoppedProcesses)}; stopped services: {FormatList(stoppedServices)}.";
            return new VpnDisconnectResult(clientName, true, details);
        }

        return new VpnDisconnectResult(clientName, false, $"Disconnect failed. CLI result: {cliResult.Message}");
    }

    private static async Task<VpnDisconnectResult> DisconnectByExecutableAsync(
        string clientName,
        IReadOnlyList<string> executableCandidates,
        string arguments,
        CancellationToken cancellationToken)
    {
        foreach (var candidate in executableCandidates)
        {
            var isAbsolutePath = Path.IsPathRooted(candidate);
            if (isAbsolutePath && !File.Exists(candidate))
            {
                continue;
            }

            var result = await RunProcessAsync(clientName, candidate, arguments, cancellationToken);
            if (result.Succeeded)
            {
                return result;
            }
        }

        return new VpnDisconnectResult(clientName, false, "Client not found or disconnect command failed.");
    }

    private static async Task<VpnDisconnectResult> RunProcessAsync(
        string clientName,
        string fileName,
        string arguments,
        CancellationToken cancellationToken)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            using var process = Process.Start(psi);
            if (process is null)
            {
                return new VpnDisconnectResult(clientName, false, "Process could not be started.");
            }

            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode == 0)
            {
                return new VpnDisconnectResult(clientName, true, "Disconnected.");
            }

            var error = await process.StandardError.ReadToEndAsync(cancellationToken);
            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            var details = string.IsNullOrWhiteSpace(error) ? output : error;
            return new VpnDisconnectResult(clientName, false, string.IsNullOrWhiteSpace(details) ? "Disconnect command failed." : details.Trim());
        }
        catch (Exception ex)
        {
            return new VpnDisconnectResult(clientName, false, ex.Message);
        }
    }

    private static List<string> StopProcesses(IReadOnlyList<string> processNames)
    {
        var stopped = new List<string>();

        foreach (var processName in processNames)
        {
            try
            {
                var candidates = Process.GetProcessesByName(processName);
                foreach (var process in candidates)
                {
                    try
                    {
                        process.Kill(entireProcessTree: true);
                        process.WaitForExit(5000);
                        stopped.Add($"{process.ProcessName}({process.Id})");
                    }
                    catch
                    {
                        // ignore and continue to next process
                    }
                }
            }
            catch
            {
                // ignore and continue to next process name
            }
        }

        return stopped;
    }

    private static List<string> StopServices(IReadOnlyList<string> serviceNames)
    {
        var stopped = new List<string>();

        foreach (var serviceName in serviceNames)
        {
            try
            {
                using var service = new ServiceController(serviceName);
                if (service.Status == ServiceControllerStatus.Stopped || service.Status == ServiceControllerStatus.StopPending)
                {
                    continue;
                }

                service.Stop();
                service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                stopped.Add(serviceName);
            }
            catch
            {
                // ignore and continue to next service
            }
        }

        return stopped;
    }

    private static string FormatList(IReadOnlyList<string> values)
    {
        return values.Count == 0 ? "none" : string.Join(", ", values);
    }
}