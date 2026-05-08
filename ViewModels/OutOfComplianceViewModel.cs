using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using hubw_locker.Models;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace hubw_locker.ViewModels
{
    public partial class RemediationTask : ObservableObject
    {
        private readonly DispatcherQueue? _dispatcher = DispatcherQueue.GetForCurrentThread();

        public string DisplayName { get; }
        public string Action { get; }
        public string Executable { get; }
        public string Argument { get; }

        private string _status = "Pending";
        public string Status
        {
            get => _status;
            set
            {
                if (_status == value) return;
                void Apply()
                {
                    _status = value;
                    OnPropertyChanged(nameof(Status));
                    OnPropertyChanged(nameof(StatusIcon));
                    OnPropertyChanged(nameof(StatusColor));
                }

                if (_dispatcher is not null && !_dispatcher.HasThreadAccess)
                    _dispatcher.TryEnqueue(Apply);
                else
                    Apply();
            }
        }

        public string StatusIcon => Status switch
        {
            "Pending"              => "○",
            _ when RemediationTaskStatus.IsRunning(Status)       => "◌",
            _ when RemediationTaskStatus.IsCompletedLike(Status) => "✓",
            _ when RemediationTaskStatus.IsFailedLike(Status)    => "✗",
            _ when RemediationTaskStatus.IsSkipped(Status)       => "—",
            _                      => "○",
        };

        public string StatusColor => Status switch
        {
            _ when RemediationTaskStatus.IsCompletedLike(Status) => "#2e7d32",
            _ when RemediationTaskStatus.IsRunning(Status)       => "#1565c0",
            _ when RemediationTaskStatus.IsFailedLike(Status)    => "#d70000",
            _                      => "#888888",
        };

        public RemediationTask(RemediationTaskConfig config)
        {
            DisplayName = config.DisplayName;
            Action = config.Action;
            Executable = config.Executable;
            Argument = config.Argument;
        }
    }

    public partial class OutOfComplianceViewModel : ObservableObject
    {
        private const string DeferStartDateValueName = "DeferStartDate";
        private const string Deferred = "NumberTimesDeferred";
        // RegKeyPath kept as a forwarding alias so any remaining call-sites compile unchanged.
        public static string RegKeyPath => RegistryService.AppKeyPath;

        private readonly int deferMaxDays;
        private readonly string deferMaxDaysText;
        public string Title { get; }
        public string Subtitle { get; }
        public string Description { get; }
        public string DeferButtonText { get; }
        public string RemediateButtonText { get; }
        public Visibility DeferButtonVisibility { get; }
        public Visibility RemediateButtonVisibility { get; }

        [ObservableProperty]
        public partial Visibility CloseButtonVisibility { get; set; }

        [ObservableProperty]
        public partial Visibility RemediateButtonDynamicVisibility { get; set; }

        [ObservableProperty]
        public partial Visibility DeferButtonDynamicVisibility { get; set; }

        [ObservableProperty]
        public partial int TasksCompleted { get; set; }

        public int TasksTotal => RemediationTasks.Count;

        public ObservableCollection<RemediationTask> RemediationTasks { get; } = new();

        public OutOfComplianceViewModel()
        {
            IConfiguration config = ConfigurationService.BuildConfiguration(reload: true);
            deferMaxDays = config.GetValue("OutOfComplianceOptions:DeferMaxDays", 7);
            deferMaxDaysText = deferMaxDays.ToString(CultureInfo.InvariantCulture);
            var today = DateTime.UtcNow.Date;
            var deferExpired = IsDeferExpired(today);

            if (deferExpired)
            {
                var deferredCount = RegistryService.ReadValue(RegistryService.AppKeyPath, Deferred);
                var daysLeftToDefer = GetDaysLeftToDefer();
                Title = config["DeferralLimitOptions:Title"] ?? (config["OutOfComplianceOptions:Title"] ?? "Out of Compliance");
                Subtitle = ApplyDeferTemplateTokens(config["DeferralLimitOptions:Subtitle"], deferMaxDaysText, deferredCount, daysLeftToDefer);
                Description = ApplyDeferTemplateTokens(config["DeferralLimitOptions:Description"], deferMaxDaysText, deferredCount, daysLeftToDefer);
                DeferButtonVisibility = Visibility.Collapsed;
                RemediateButtonVisibility = Visibility.Visible;
            }
            else
            {
                var deferredCount = RegistryService.ReadValue(RegistryService.AppKeyPath, Deferred);
                var daysLeftToDefer = GetDaysLeftToDefer();
                Title = config["OutOfComplianceOptions:Title"] ?? "Out of Compliance";
                Subtitle = ApplyDeferTemplateTokens(config["OutOfComplianceOptions:Subtitle"], deferMaxDaysText, deferredCount, daysLeftToDefer);
                Description = ApplyDeferTemplateTokens(config["OutOfComplianceOptions:Description"], deferMaxDaysText, deferredCount, daysLeftToDefer);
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

            CloseButtonVisibility = Visibility.Collapsed;
            RemediateButtonDynamicVisibility = Visibility.Visible;
            DeferButtonDynamicVisibility = DeferButtonVisibility;
        }

        [RelayCommand]
        private void CloseAction()
        {
            Application.Current.Exit();
        }

        [RelayCommand]
        private void DeferAction()
        {
            var today = DateTime.UtcNow.Date;
            RegistryService.WriteValue(DeferStartDateValueName, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            var deferredCount = RegistryService.ReadValue(RegistryService.AppKeyPath, Deferred);
            var count = int.TryParse(deferredCount, out var d) ? d + 1 : 1;
            RegistryService.WriteValue(Deferred, count.ToString(CultureInfo.InvariantCulture));
            ScheduledTaskService.EnsureDailyLaunchTask();
            Debug.WriteLine($"DeferStartDate set to {today:yyyy-MM-dd}.");
            Application.Current.Exit();
        }

        [RelayCommand]
        private async Task RemediateAction()
        {
            var allDone = await RemediationWorkflowService.RunAsync(
                RemediationTasks,
                completed => TasksCompleted = completed,
                logPrefix: "Remediation");

            if (allDone)
            {
                DeferButtonDynamicVisibility = Visibility.Collapsed;
                RemediateButtonDynamicVisibility = Visibility.Collapsed;
                CloseButtonVisibility = Visibility.Visible;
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
            var existing = RegistryService.ReadValue(RegistryService.AppKeyPath, DeferStartDateValueName);
            if (!TryParseDate(existing, out var deferStartDate))
                return false;
            return todayUtc >= deferStartDate.AddDays(deferMaxDays);
        }

        private string GetDeferEndDateText()
        {
            var existing = RegistryService.ReadValue(RegistryService.AppKeyPath, DeferStartDateValueName);
            if (!TryParseDate(existing, out var parsedDeferStartDate))
                return string.Empty;
            return parsedDeferStartDate.AddDays(deferMaxDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private string GetDaysLeftToDefer()
        {
            var daysLeft = deferMaxDays;
            var raw = RegistryService.ReadValue(RegistryService.AppKeyPath, DeferStartDateValueName);
            if (TryParseDate(raw, out var deferStartDate))
            {
                var elapsed = (DateTime.UtcNow.Date - deferStartDate.Date).Days;
                daysLeft = Math.Max(0, deferMaxDays - elapsed);
            }
            return daysLeft.ToString(CultureInfo.InvariantCulture);
        }

        private static string ApplyDeferTemplateTokens(string? template, string deferMaxDays, string? deferredCount, string deferDaysLeft)
        {
            var text = template ?? string.Empty;

            // Accepts {DeferMaxDays}, { defermaxdays }, {DEFERRED}, etc.
            text = Regex.Replace(text, "\\{\\s*DeferMaxDays\\s*\\}", deferMaxDays, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            text = Regex.Replace(text, "\\{\\s*Deferred\\s*\\}", deferredCount ?? "0", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            text = Regex.Replace(text, "\\{\\s*DeferDaysLeft\\s*\\}", deferDaysLeft, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            return text;
        }
    }
}
