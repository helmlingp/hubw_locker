using System.Text;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.ViewModels
{
    public partial class OfflineViewModel : ObservableObject
    {
        public string Title { get; }
        public string Subtitle { get; }
        public string Description { get; }
        public string DisconnectVpnButtonText { get; }

        private bool isDisconnectingInProgress;
        private string vpnDisconnectStatusMessage = string.Empty;

        public bool IsDisconnectingInProgress
        {
            get => isDisconnectingInProgress;
            private set
            {
                if (SetProperty(ref isDisconnectingInProgress, value))
                {
                    OnPropertyChanged(nameof(IsDisconnectButtonEnabled));
                }
            }
        }

        public string VpnDisconnectStatusMessage
        {
            get => vpnDisconnectStatusMessage;
            private set => SetProperty(ref vpnDisconnectStatusMessage, value);
        }

        public bool IsDisconnectButtonEnabled => !IsDisconnectingInProgress;

        public OfflineViewModel()
        {
            IConfiguration config = ConfigurationService.BuildConfiguration();

            Title = config["OfflineOptions:Title"] ?? "Offline";
            Subtitle = config["OfflineOptions:Subtitle"] ?? string.Empty;
            Description = config["OfflineOptions:Description"] ?? string.Empty;
            DisconnectVpnButtonText = config["OfflineOptions:DisconnectVpnButtonText"] ?? "Disconnect VPN";
        }

        [RelayCommand]
        private async Task DisconnectVpn()
        {
            IsDisconnectingInProgress = true;
            VpnDisconnectStatusMessage = string.Empty;

            try
            {
                var results = await VpnDisconnectService.DisconnectAllKnownClientsAsync();
                var statusBuilder = new StringBuilder();

                foreach (var result in results)
                {
                    var icon = result.Succeeded ? "✅" : "❌";
                    statusBuilder.AppendLine($"{icon} {result.ClientName}: {result.Message}");
                }

                VpnDisconnectStatusMessage = statusBuilder.ToString().TrimEnd();
            }
            catch (Exception ex)
            {
                VpnDisconnectStatusMessage = $"Failed to disconnect VPN: {ex.Message}";
            }
            finally
            {
                IsDisconnectingInProgress = false;
            }
        }
    }
}