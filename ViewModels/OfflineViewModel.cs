using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;
using hubw_locker.Models;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Xaml;

namespace hubw_locker.ViewModels
{
    public partial class OfflineViewModel : ObservableObject
    {
        private readonly int OfflineMaxDays;
        private readonly string OfflineMaxDaysText;
        public string Title { get; }
        public string Subtitle { get; }
        public string Description { get; }
        public string RemediateButtonText { get; }

        public ObservableCollection<RemediationTask> RemediationTasks { get; } = new();
        public Visibility HasRemediationTasks => RemediationTasks.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        [ObservableProperty]
        public partial Visibility RemediateButtonDynamicVisibility { get; set; }

        [ObservableProperty]
        public partial Visibility CloseButtonVisibility { get; set; }

        [ObservableProperty]
        public partial int TasksCompleted { get; set; }

        public int TasksTotal => RemediationTasks.Count;

        public OfflineViewModel()
        {
            IConfiguration config = ConfigurationService.BuildConfiguration(reload: true);
            OfflineMaxDays = config.GetValue("OfflineOptions:OfflineMaxDays", 7);
            OfflineMaxDaysText = OfflineMaxDays.ToString(CultureInfo.InvariantCulture);
            Title = config["OfflineOptions:Title"] ?? "Offline";
            Subtitle = ApplyOfflineTemplateTokens(config["OfflineOptions:Subtitle"], OfflineMaxDaysText);
            Description = ApplyOfflineTemplateTokens(config["OfflineOptions:Description"], OfflineMaxDaysText);

            RemediateButtonText = config["OfflineOptions:RemediateButtonText"]
                ?? config["OfflineOptions:OfflineButtonText"]
                ?? config["OfflineOptions:RemediateButton"]
                ?? "Remediate";

            var tasks = config.GetSection("OfflineOptions:RemediationTasks")
                              .Get<List<RemediationTaskConfig>>();
            if (tasks != null)
            {
                foreach (var task in tasks)
                    RemediationTasks.Add(new RemediationTask(task));
            }

            RemediateButtonDynamicVisibility = Visibility.Visible;
            CloseButtonVisibility = Visibility.Collapsed;
        }

        [RelayCommand]
        private void CloseAction()
        {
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
                RemediateButtonDynamicVisibility = Visibility.Collapsed;
                CloseButtonVisibility = Visibility.Visible;
            }
        }

        private static string ApplyOfflineTemplateTokens(string? template, string offlineMaxDays)
        {
            var text = template ?? string.Empty;

            // Accepts {OfflineMaxDays}, { offlinemaxdays }, etc.
            text = Regex.Replace(text, "\\{\\s*OfflineMaxDays\\s*\\}", offlineMaxDays, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            return text;
        }

    }
}