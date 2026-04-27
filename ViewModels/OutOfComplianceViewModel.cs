using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Xaml;

namespace hubw_locker.ViewModels
{
    public partial class RemediationTask : ObservableObject
    {
        public string Name { get; }
        public string Executable { get; }
        public string Argument { get; }

        [ObservableProperty]
        private string status = "Pending";

        public RemediationTask(string name, string executable, string argument)
        {
            Name = name;
            Executable = executable;
            Argument = argument;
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

        public OutOfComplianceViewModel()
        {
            deferMaxDays = config.GetValue("OutOfComplianceOptions:DeferMaxDays", 7);
            deferMaxDaysText = deferMaxDays.ToString(CultureInfo.InvariantCulture);
            var today = DateTime.UtcNow.Date;
            var deferExpired = IsDeferExpired(today);

            if (deferExpired)
            {
                Title = config["DeferralLimitOptions:Title"] ?? (config["OutOfComplianceOptions:Title"] ?? "Out of Compliance");
                Subtitle = config["DeferralLimitOptions:Subtitle"] ?? string.Empty
                    .Replace("{deferExpired}", GetDeferEndDateText(), StringComparison.Ordinal);
                Description = config["DeferralLimitOptions:Description"] ?? string.Empty;
                DeferButtonVisibility = Visibility.Collapsed;
                RemediateButtonVisibility = Visibility.Visible;
            }
            else
            {
                var deferredCount = registryService.GetRegistryKey(Deferred);
                var daysLeftToDefer = GetDaysLeftToDefer();
                Title = config["OutOfComplianceOptions:Title"] ?? "Out of Compliance";
                Subtitle = config["OutOfComplianceOptions:Subtitle"] ?? string.Empty;
                Subtitle = Subtitle
                    .Replace("{DeferMaxDays}", deferMaxDaysText, StringComparison.Ordinal);
                Subtitle = Subtitle
                    .Replace("{Deferred}", deferredCount ?? "0", StringComparison.Ordinal);
                Subtitle = Subtitle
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

            // Load remediation tasks from config
            var tasks = config.GetSection("OutOfComplianceOptions:RemediationTasks").Get<List<Models.RemediationTaskConfig>>();
            if (tasks != null)
            {
                foreach (var task in tasks)
                {
                    RemediationTasks.Add(new RemediationTask(task.Name, task.Executable, task.Argument));
                }
            }
        }

        [RelayCommand]
        private void DeferAction()
        {
            var today = DateTime.UtcNow.Date;
            registryService.SetRegistryKey(DeferStartDateValueName, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            var deferredCount = registryService.GetRegistryKey(Deferred);
            if (int.TryParse(deferredCount, out var count))
            {
                count++;
            }
            else
            {
                count = 1;
            }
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

                task.Status = "Running...";

                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = task.Executable,
                        Arguments = task.Argument,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };

                    var process = Process.Start(psi);
                    if (process != null)
                    {
                        await process.WaitForExitAsync();
                        task.Status = process.ExitCode == 0 ? "Completed" : $"Failed (exit {process.ExitCode})";
                    }
                    else
                    {
                        task.Status = "Failed (could not start)";
                    }
                }
                catch (Exception ex)
                {
                    task.Status = $"Error: {ex.Message}";
                    Debug.WriteLine($"Remediation task '{task.Name}' failed: {ex}");
                }

                Debug.WriteLine($"Remediation task '{task.Name}' status: {task.Status} ({i + 1}/{RemediationTasks.Count})");
            }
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
            {
                return false;
            }

            var expiresOn = deferStartDate.AddDays(deferMaxDays);
            return todayUtc >= expiresOn;
        }

        private string GetDeferEndDateText()
        {
            var existing = registryService.GetRegistryKey(DeferStartDateValueName);
            if (!TryParseDate(existing, out var parsedDeferStartDate))
            {
                return string.Empty;
            }

            var expiresOn = parsedDeferStartDate.AddDays(deferMaxDays);
            return expiresOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private string GetDaysLeftToDefer()
        {
            var daysLeftToDefer = deferMaxDays;
            var deferStartDateRaw = registryService.GetRegistryKey(DeferStartDateValueName);
            if (TryParseDate(deferStartDateRaw, out var deferStartDate))
            {
                var elapsedDays = (DateTime.UtcNow.Date - deferStartDate.Date).Days;
                daysLeftToDefer = Math.Max(0, deferMaxDays - elapsedDays);
            }

            return daysLeftToDefer.ToString(CultureInfo.InvariantCulture);
        }
    }
}
