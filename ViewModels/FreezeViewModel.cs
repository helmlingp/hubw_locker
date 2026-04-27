using System.Diagnostics;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Xaml;

namespace hubw_locker.ViewModels
{
    public partial class FreezeViewModel : ObservableObject
    {
        private readonly string defaultDescription;
        public string Title { get; }
        public string Subtitle { get; }
        public string Description { get; }

        [ObservableProperty]
        private partial string UnlockCodeErrorMessage { get; set; }

        private string description = string.Empty;
        public string UnlockButtonText { get; }

        public FreezeViewModel()
        {
            IConfiguration config = ConfigurationService.BuildConfiguration();

            Title = config["FreezeOptions:Title"] ?? (config["FreezeOptions:Title"] ?? "Device Frozen");
            Subtitle = config["FreezeOptions:Subtitle"] ?? string.Empty;
            defaultDescription = config["FreezeOptions:Description"] ?? string.Empty;

            Description = defaultDescription;
            UnlockButtonText = config["FreezeOptions:UnlockButtonText"] ?? "Unlock Code";
            _ = UnlockCodeService.GenerateUnlockCode();

        }

        [RelayCommand]
        private void UnlockAction(string? enteredCode)
        {
            if (!UnlockCodeService.IsValidUnlockCode(enteredCode))
            {
                Debug.WriteLine("Invalid unlock code.");
                UnlockCodeErrorMessage = $"Invalid unlock code. Please try again.";
                return;
            }

            Debug.WriteLine("Valid unlock code entered.");
            FreezeModeService.DisableFreezeMode();
            Application.Current.Exit();
        }
    }
}
