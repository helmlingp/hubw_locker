using System.Runtime.InteropServices;
using hubw_locker.Services;
using hubw_locker.Views;
using Microsoft.UI.Xaml;

namespace hubw_locker
{
    public partial class App : Application
    {
        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll")]
        private static extern bool FreeConsole();

        private MainWindow? MainWindow;

        public App()
        {
            this.InitializeComponent();
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            var args = Environment.GetCommandLineArgs();
            var adminIdx = Array.FindIndex(args, a => a.Equals("--admin", StringComparison.OrdinalIgnoreCase));

            if (adminIdx >= 0)
            {
                RunAdminMode(args, adminIdx);
                return;
            }

            MainWindow ??= new MainWindow();
            MainWindow.Activate();
        }

        private static void RunAdminMode(string[] args, int adminIdx)
        {
            AllocConsole();

            try
            {
                // Accept: --admin <serial>  or  --admin --serial <serial>
                string? serial = null;
                if (adminIdx + 1 < args.Length)
                {
                    var nextArg = args[adminIdx + 1];
                    if (nextArg.Equals("--serial", StringComparison.OrdinalIgnoreCase))
                    {
                        if (adminIdx + 2 < args.Length)
                            serial = args[adminIdx + 2];
                    }
                    else if (!nextArg.StartsWith("--"))
                    {
                        serial = nextArg;
                    }
                }

                if (string.IsNullOrWhiteSpace(serial))
                {
                    Console.WriteLine("Usage: hubw_locker.exe --admin <device-serial>");
                    Console.WriteLine();
                    Console.WriteLine("  <device-serial>  The BIOS serial number shown on the locked device screen.");
                    Console.WriteLine("                   Equivalent to: (Get-CimInstance -ClassName Win32_BIOS).SerialNumber");
                    Console.WriteLine();
                    Console.ReadKey();
                    Application.Current.Exit();
                    return;
                }

                var master = MasterSecretService.Load();
                var seed = DeviceSeedService.Derive(master, serial);

                Console.WriteLine();
                if (!AdminPinService.PromptAndVerify())
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine();
                    Console.WriteLine("  Access denied. Too many incorrect PIN attempts.");
                    Console.ResetColor();
                    Console.ReadKey();
                    Application.Current.Exit();
                    return;
                }

                var now = DateTimeOffset.UtcNow;
                var stepSec = TotpService.TimeStepSeconds;

                var windowStart = DateTimeOffset.FromUnixTimeSeconds(
                    now.ToUnixTimeSeconds() / stepSec * stepSec);
                var windowEnd = windowStart.AddSeconds(stepSec);
                var secondsRemaining = (int)(windowEnd - now).TotalSeconds;

                var current = TotpService.Compute(seed, now);
                var previous = TotpService.Compute(seed, now.AddSeconds(-stepSec));
                var next = TotpService.Compute(seed, now.AddSeconds(stepSec));

                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"  *** VERIFY DEVICE SERIAL: {serial} ***");
                Console.WriteLine($"  Confirm the serial number on the locked device screen matches");
                Console.WriteLine($"  the serial above before providing the unlock code.");
                Console.ResetColor();
                Console.WriteLine();
                Console.WriteLine($"  Device serial : {serial}");
                Console.WriteLine($"  UTC time      : {now:yyyy-MM-dd HH:mm:ss} UTC");
                Console.WriteLine();
                Console.WriteLine($"  Current code  : {current}   (valid for {secondsRemaining / 60:D2}:{secondsRemaining % 60:D2})");
                Console.WriteLine($"  Previous code : {previous}   (expired)");
                Console.WriteLine($"  Next code     : {next}   (valid in {secondsRemaining / 60:D2}:{secondsRemaining % 60:D2})");
                Console.WriteLine();
                Console.WriteLine("  Use the current code. If it fails, try the previous code (clock drift).");
                Console.WriteLine();
                Console.Write("  Press any key to exit...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.ReadKey();
            }
            finally
            {
                FreeConsole();
            }

            Application.Current.Exit();
        }
    }
}
