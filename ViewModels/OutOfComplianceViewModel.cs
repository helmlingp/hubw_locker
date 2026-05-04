using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.ServiceProcess;
using hubw_locker.Models;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Xaml;

namespace hubw_locker.ViewModels
{
    public partial class RemediationTask : ObservableObject
    {
        public string DisplayName { get; }
        public string Action { get; }
        public string Executable { get; }
        public string Argument { get; }
        public string Confirm { get; }

        [ObservableProperty]
        private string status = "Pending";

        public RemediationTask(RemediationTaskConfig config)
        {
            DisplayName = config.DisplayName;
            Action = config.Action;
            Executable = config.Executable;
            Argument = config.Argument;
            Confirm = config.Confirm;
        }
    }

    public partial class OutOfComplianceViewModel : ObservableObject
    {
        private const string DeferStartDateValueName = "DeferStartDate";
        private const string Deferred = "NumberTimesDeferred";
        private readonly RegistryService registryService = new();
        private static readonly IConfiguration config = ConfigurationService.BuildConfiguration();
        public static string RegKeyPath =
            (config["LocalSettingsOptions:RegistryKey"] ?? "HKEY_LOCAL_MACHINE\\SOFTWARE\\hubw_locker")
            .Replace("HKEY_LOCAL_MACHINE\\", "", StringComparison.OrdinalIgnoreCase);

        private readonly int deferMaxDays;
        private readonly string deferMaxDaysText;
        public string Title { get; }
        public string Subtitle { get; }
        public string Description { get; }
        public string DeferButtonText { get; }
        public string RemediateButtonText { get; }
        public Visibility DeferButtonVisibility { get; }
        public Visibility RemediateButtonVisibility { get; }

        public ObservableCollection<RemediationTask> RemediationTasks { get; } = new();

        /// <summary>
        /// Wired up by the View code-behind. Called before each workflow action that has a
        /// non-empty Confirm message. Returns true if the user confirmed, false to skip the task.
        /// </summary>
        public Func<string, Task<bool>>? ConfirmAsync { get; set; }

        public OutOfComplianceViewModel()
        {
            deferMaxDays = config.GetValue("OutOfComplianceOptions:DeferMaxDays", 7);
            deferMaxDaysText = deferMaxDays.ToString(CultureInfo.InvariantCulture);
            var today = DateTime.UtcNow.Date;
            var deferExpired = IsDeferExpired(today);

            if (deferExpired)
            {
                Title = config["DeferralLimitOptions:Title"] ?? (config["OutOfComplianceOptions:Title"] ?? "Out of Compliance");
                var rawSubtitle = config["DeferralLimitOptions:Subtitle"] ?? string.Empty;
                Subtitle = rawSubtitle.Replace("{deferExpired}", GetDeferEndDateText(), StringComparison.Ordinal);
                Description = config["DeferralLimitOptions:Description"] ?? string.Empty;
                DeferButtonVisibility = Visibility.Collapsed;
                RemediateButtonVisibility = Visibility.Visible;
            }
            else
            {
                var deferredCount = registryService.GetRegistryKey(Deferred);
                var daysLeftToDefer = GetDaysLeftToDefer();
                Title = config["OutOfComplianceOptions:Title"] ?? "Out of Compliance";
                Subtitle = (config["OutOfComplianceOptions:Subtitle"] ?? string.Empty)
                    .Replace("{DeferMaxDays}", deferMaxDaysText, StringComparison.Ordinal)
                    .Replace("{Deferred}", deferredCount ?? "0", StringComparison.Ordinal)
                    .Replace("{DeferDaysLeft}", daysLeftToDefer, StringComparison.Ordinal);
                Description = config["OutOfComplianceOptions:Description"] ?? string.Empty;
                DeferButtonVisibility = Visibility.Visible;
                RemediateButtonVisibility = Visibility.Visible;
            }

            DeferButtonText = config["OutOfComplianceOptions:DeferButtonText"]
                ?? config["OutOfComplianceOptions:DeferButton"]
                ?? "Defer";
            RemediateButtonText = config["OutOfComplianceOptions:RemediateButtonText"]
                ?? config["OutOfComplianceOptions:RemediateButton"]
                ?? "Remediate";

            var tasks = config.GetSection("OutOfComplianceOptions:RemediationTasks")
                              .Get<List<RemediationTaskConfig>>();
            if (tasks != null)
            {
                foreach (var task in tasks)
                    RemediationTasks.Add(new RemediationTask(task));
            }
        }

        [RelayCommand]
        private void DeferAction()
        {
            var today = DateTime.UtcNow.Date;
            registryService.SetRegistryKey(DeferStartDateValueName, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            var deferredCount = registryService.GetRegistryKey(Deferred);
            var count = int.TryParse(deferredCount, out var c) ? c + 1 : 1;
            registryService.SetRegistryKey(Deferred, count.ToString(CultureInfo.InvariantCulture));
            ScheduledTaskService.EnsureDailyLaunchTask();
            Debug.WriteLine($"DeferStartDate set to {today:yyyy-MM-dd}.");
            Application.Current.Exit();
        }

        [RelayCommand]
        private async Task RemediateAction()
        {
            for (var i = 0; i < RemediationTasks.Count; i++)
            {
                var task = RemediationTasks[i];
                if (task.Status == "Completed")
                    continue;

                // Confirm before executing if a prompt is configured
                if (!string.IsNullOrWhiteSpace(task.Confirm) && ConfirmAsync is not null)
                {
                    var confirmed = await ConfirmAsync(task.Confirm);
                    if (!confirmed)
                    {
                        task.Status = "Skipped";
                        continue;
                    }
                }

                task.Status = "Running...";

                try
                {
                    await DispatchWorkflowAction(task);
                }
                catch (Exception ex)
                {
                    task.Status = $"Error: {ex.Message}";
                    Debug.WriteLine($"Remediation task '{task.DisplayName}' failed: {ex}");
                }

                Debug.WriteLine($"Remediation task '{task.DisplayName}': {task.Status} ({i + 1}/{RemediationTasks.Count})");
            }
        }

        private async Task DispatchWorkflowAction(RemediationTask task)
        {
            switch (task.Action.ToUpperInvariant())
            {
                case "HUBSYNC":
                    await RunProcessAsync("powershell.exe",
                        "-NoProfile -ExecutionPolicy Bypass -Command " +
                        "\"& 'C:\\Program Files (x86)\\Airwatch\\Agent\\HubInstaller.exe' /SyncDevice\"",
                        task);
                    break;

                case "RESTARTSERVICE":
                    await RestartServiceAsync(task.Argument, task);
                    break;

                case "RUNPOWERSHELL":
                    await RunProcessAsync("powershell.exe",
                        $"-NoProfile -ExecutionPolicy Bypass -File \"{task.Argument}\"",
                        task);
                    break;

                case "OPENURL":
                    Process.Start(new ProcessStartInfo(task.Argument) { UseShellExecute = true });
                    task.Status = "Opened";
                    break;

                default:
                    // Legacy: Executable + Argument
                    if (!string.IsNullOrWhiteSpace(task.Executable))
                        await RunProcessAsync(task.Executable, task.Argument, task);
                    else
                        task.Status = "Skipped (no action)";
                    break;
            }
        }

        private static async Task RunProcessAsync(string fileName, string arguments, RemediationTask task)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            var process = Process.Start(psi);
            if (process is null)
            {
                task.Status = "Failed (could not start)";
                return;
            }
            await process.WaitForExitAsync();
            task.Status = process.ExitCode == 0 ? "Completed" : $"Failed (exit {process.ExitCode})";
        }

        private static async Task RestartServiceAsync(string serviceName, RemediationTask task)
        {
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

        private static bool TryParseDate(string? rawDate, out DateTime parsedDate)
        {
            return DateTime.TryParseExact(
                rawDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out parsedDate);
        }

        private bool IsDeferExpired(DateTime todayUtc)
        {
            var existing = registryService.GetRegistryKey(DeferStartDateValueName);
            if (!TryParseDate(existing, out var deferStartDate))
                return false;
            return todayUtc >= deferStartDate.AddDays(deferMaxDays);
        }

        private string GetDeferEndDateText()
        {
            var existing = registryService.GetRegistryKey(DeferStartDateValueName);
            if (!TryParseDate(existing, out var parsedDeferStartDate))
                return string.Empty;
            return parsedDeferStartDate.AddDays(deferMaxDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private string GetDaysLeftToDefer()
        {
            var daysLeft = deferMaxDays;
            var raw = registryService.GetRegistryKey(DeferStartDateValueName);
            if (TryParseDate(raw, out var deferStartDate))
            {
                var elapsed = (DateTime.UtcNow.Date - deferStartDate.Date).Days;
                daysLeft = Math.Max(0, deferMaxDays - elapsed);
            }
            return daysLeft.ToString(CultureInfo.InvariantCulture);
        }
    }
}
