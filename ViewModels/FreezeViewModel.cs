using System.Diagnostics;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Xaml;

namespace hubw_locker.ViewModels
{
    public partial class FreezeViewModel : ObservableObject
    {
        public string Title { get; }
        public string Subtitle { get; }
        public string Description { get; }
        public string UnlockButtonText { get; }

        [ObservableProperty]
        private partial string UnlockCodeErrorMessage { get; set; }

        public FreezeViewModel()
        {
            IConfiguration config = ConfigurationService.BuildConfiguration();
            Title = config["FreezeOptions:Title"] ?? "Device Frozen";
            Subtitle = config["FreezeOptions:Subtitle"] ?? string.Empty;
            Description = config["FreezeOptions:Description"] ?? string.Empty;
            UnlockButtonText = config["FreezeOptions:UnlockButtonText"] ?? "Unlock";
        }

        [RelayCommand]
        private void UnlockAction(string? enteredCode)
        {
            if (UnlockCodeService.IsLockedOut())
            {
                UnlockCodeErrorMessage = "Too many failed attempts. Please wait and try again.";
                return;
            }

            if (!UnlockCodeService.IsValidUnlockCode(enteredCode))
            {
                Debug.WriteLine("Invalid unlock code.");
                var remaining = UnlockCodeService.RemainingAttempts();
                UnlockCodeErrorMessage = remaining > 0
                    ? $"Invalid code. {remaining} attempt(s) remaining this hour."
                    : "Too many failed attempts. Please wait and try again.";
                return;
            }

            Debug.WriteLine("Valid unlock code entered.");
            FreezeModeService.DisableFreezeMode();
            Application.Current.Exit();
        }
    }
}
