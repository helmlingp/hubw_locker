using hubw_locker.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media;

namespace hubw_locker.Views;

public sealed partial class AdminWindow : Page
{
    private const int MaxPinAttempts = 3;
    private int failedAttempts;
    private readonly DispatcherTimer countdownTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private string? activeSerial;
    private string? activeSeed;

    public AdminWindow()
    {
        InitializeComponent();
        countdownTimer.Tick += CountdownTimer_Tick;
        Unloaded += AdminWindow_Unloaded;

        var logoUri = LogoService.TryGetOverrideLogoUri();
        if (logoUri is not null)
        {
            LogoImage.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(logoUri);
        }
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is string serial && !string.IsNullOrWhiteSpace(serial))
        {
            SerialTextBox.Text = serial;
        }
    }

    private void AdminWindow_Unloaded(object sender, RoutedEventArgs e)
    {
        countdownTimer.Stop();
    }

    private void GenerateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Foreground = new SolidColorBrush(Colors.DarkRed);

            var serial = SerialTextBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(serial))
            {
                StatusText.Text = "Enter a device serial number.";
                return;
            }

            if (!AdminPinService.VerifyPin(PinBox.Password))
            {
                failedAttempts++;
                var remaining = Math.Max(0, MaxPinAttempts - failedAttempts);

                if (remaining <= 0)
                {
                    GenerateButton.IsEnabled = false;
                    PinBox.IsEnabled = false;
                    SerialTextBox.IsEnabled = false;
                    StatusText.Text = "Access denied. Too many incorrect PIN attempts.";
                    return;
                }

                StatusText.Text = $"Incorrect PIN. Attempts remaining: {remaining}.";
                return;
            }

            failedAttempts = 0;

            var master = MasterSecretService.Load();
            activeSerial = serial;
            activeSeed = DeviceSeedService.Derive(master, serial);

            UpdateCodeDisplay();
            countdownTimer.Start();

            StatusText.Foreground = new SolidColorBrush(Colors.DarkGreen);
            StatusText.Text = "Code generated. Verify serial number before sharing the code with the user.";
        }
        catch (Exception ex)
        {
            StatusText.Foreground = new SolidColorBrush(Colors.DarkRed);
            StatusText.Text = $"Error: {ex.Message}";
        }
    }

    private void CountdownTimer_Tick(object? sender, object e)
    {
        UpdateCodeDisplay();
    }

    private void UpdateCodeDisplay()
    {
        if (string.IsNullOrWhiteSpace(activeSerial) || string.IsNullOrWhiteSpace(activeSeed))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var stepSec = TotpService.TimeStepSeconds;
        var windowStart = DateTimeOffset.FromUnixTimeSeconds(now.ToUnixTimeSeconds() / stepSec * stepSec);
        var windowEnd = windowStart.AddSeconds(stepSec);
        var secondsRemaining = (int)Math.Max(0, (windowEnd - now).TotalSeconds);

        var current = TotpService.Compute(activeSeed, now);
        var previous = TotpService.Compute(activeSeed, now.AddSeconds(-stepSec));
        var next = TotpService.Compute(activeSeed, now.AddSeconds(stepSec));

        SerialResultText.Text = $"Device serial : {activeSerial}";
        UtcResultText.Text = $"UTC time      : {now:yyyy-MM-dd HH:mm:ss} UTC";
        CurrentCodeText.Text = $"Current code  : {current}   (valid for {secondsRemaining / 60:D2}:{secondsRemaining % 60:D2})";
        PreviousCodeText.Text = $"Previous code : {previous}   (expired)";
        NextCodeText.Text = $"Next code     : {next}   (valid in {secondsRemaining / 60:D2}:{secondsRemaining % 60:D2})";
    }
}
