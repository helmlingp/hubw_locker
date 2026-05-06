using System.Diagnostics;
using System.ServiceProcess;
using hubw_locker.Models;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

public static class VpnDisconnectService
{
    public sealed record VpnDisconnectResult(string ClientName, bool Succeeded, string Message);

    private static List<VpnClientConfig>? _clients;

    private static List<VpnClientConfig> Clients
    {
        get
        {
            if (_clients is not null)
                return _clients;

            var config = ConfigurationService.BuildConfiguration();
            _clients = config.GetSection("VpnOptions:Clients").Get<List<VpnClientConfig>>() ?? [];
            return _clients;
        }
    }

    /// <summary>
    /// Registers or replaces a VPN client config at runtime (e.g. from a UEM-pushed override).
    /// Call after BuildConfiguration to ensure the list is already initialised.
    /// </summary>
    public static void RegisterVpnClient(VpnClientConfig client)
    {
        ArgumentNullException.ThrowIfNull(client);
        Clients.RemoveAll(c => string.Equals(c.Name, client.Name, StringComparison.OrdinalIgnoreCase));
        Clients.Add(client);
    }

    public static async Task<IReadOnlyList<VpnDisconnectResult>> DisconnectAllKnownClientsAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<VpnDisconnectResult>(Clients.Count);

        foreach (var client in Clients)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                results.Add(await DisconnectWithFallbackAsync(client, cancellationToken));
            }
            catch (Exception ex)
            {
                results.Add(new VpnDisconnectResult(client.Name, false, ex.Message));
            }
        }

        return results;
    }

    private static async Task<VpnDisconnectResult> DisconnectWithFallbackAsync(
        VpnClientConfig client,
        CancellationToken cancellationToken)
    {
        var cliResult = await DisconnectByExecutableAsync(client.Name, client.ExecutableCandidates, client.DisconnectArgument, cancellationToken);
        if (cliResult.Succeeded)
        {
            return cliResult;
        }

        var stoppedProcesses = StopProcesses(client.ProcessNames);
        var stoppedServices = StopServices(client.ServiceNames);

        if (stoppedProcesses.Count > 0 || stoppedServices.Count > 0)
        {
            var details = $"CLI disconnect unavailable/failed. Stopped processes: {FormatList(stoppedProcesses)}; stopped services: {FormatList(stoppedServices)}.";
            return new VpnDisconnectResult(client.Name, true, details);
        }

        return new VpnDisconnectResult(client.Name, false, $"Disconnect failed. CLI result: {cliResult.Message}");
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

            var result = await ProcessService.RunAsync(psi, cancellationToken);
            if (!result.Started)
            {
                return new VpnDisconnectResult(clientName, false, "Process could not be started.");
            }

            if (result.ExitCode == 0)
            {
                return new VpnDisconnectResult(clientName, true, "Disconnected.");
            }

            var details = string.IsNullOrWhiteSpace(result.StandardError) ? result.StandardOutput : result.StandardError;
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