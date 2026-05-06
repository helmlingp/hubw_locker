using System.Diagnostics;
using hubw_locker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Xaml;

namespace hubw_locker.ViewModels
{
    public partial class LockViewModel : ObservableObject
    {
        public string Title { get; }
        public string Subtitle { get; }
        public string Description { get; }
        public string UnlockButtonText { get; }

        /// <summary>Device serial displayed on screen so the user can read it to service desk.</summary>
        public string DeviceCode { get; }

        [ObservableProperty]
        public partial string UnlockCodeErrorMessage { get; set; }

        [ObservableProperty]
        public partial string TimeRemaining { get; set; }

        private readonly DispatcherTimer _countdownTimer;

        public LockViewModel()
        {
            IConfiguration config = ConfigurationService.BuildLocalSettingsOnlyConfiguration(reload: true);
            Title = config["LockOptions:Title"] ?? "Device Locked";
            Subtitle = config["LockOptions:Subtitle"] ?? string.Empty;
            Description = config["LockOptions:Description"] ?? string.Empty;
            UnlockButtonText = config["LockOptions:UnlockButtonText"] ?? "Unlock";

            DeviceCode = DeviceSeedService.GetDeviceSerial();

            _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _countdownTimer.Tick += (_, _) => UpdateCountdown();
            _countdownTimer.Start();
            UpdateCountdown();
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
            _countdownTimer.Stop();
            LockModeService.DisableLockMode();
            Application.Current.Exit();
        }

        private void UpdateCountdown()
        {
            var now = DateTimeOffset.UtcNow;
            var windowEnd = DateTimeOffset.FromUnixTimeSeconds(
                (now.ToUnixTimeSeconds() / TotpService.TimeStepSeconds + 1) * TotpService.TimeStepSeconds);
            var remaining = windowEnd - now;
            TimeRemaining = $"Valid for {(int)remaining.TotalMinutes:D2}:{remaining.Seconds:D2}";
        }
    }
}
