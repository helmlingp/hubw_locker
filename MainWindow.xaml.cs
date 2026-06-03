using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Extensions.Configuration;
using WinUIEx;
using hubw_locker.Services;
using hubw_locker.Views;
using hubw_locker.ViewModels;

namespace hubw_locker
{
    public partial class MainWindow : WinUIEx.WindowEx
    {
        private bool isLockMode;

        public MainWindow()
        {
            this.InitializeComponent();

            // Check command line arguments for lock/compliance/offline modes
            var args = Environment.GetCommandLineArgs();
            var adminIdx = Array.FindIndex(args, arg => string.Equals(arg, "--admin", StringComparison.OrdinalIgnoreCase));
            isLockMode = args.Any(arg => string.Equals(arg, "--lock", StringComparison.OrdinalIgnoreCase));
            bool isComplianceMode = args.Any(arg => string.Equals(arg, "--compliance", StringComparison.OrdinalIgnoreCase));
            isLockMode = isLockMode || LockModeService.IsLockModeEnabled();

            // setup the window properties
            this.IsShownInSwitchers = false;
            this.ExtendsContentIntoTitleBar = true;

            if (adminIdx >= 0)
            {
                PositionWindowRightSide();
                var serial = ParseAdminSerialArg(args, adminIdx);
                RootFrame.Navigate(typeof(hubw_locker.Views.AdminWindow), serial);
                return;
            }

            this.CenterOnScreen();
           
            if (isLockMode)
            {
                LockModeService.EnableLockMode();
                ConfigureLockWindowMode();
                RootFrame.Navigate(typeof(hubw_locker.Views.LockPage));
            }
            else if (isComplianceMode)
            {
                RootFrame.Navigate(typeof(hubw_locker.Views.OutOfCompliancePage));
            }
            else
            {
                IConfiguration config = ConfigurationService.BuildConfiguration();
                var offlineMaxDays = config.GetValue("OfflineOptions:OfflineMaxDays", 14);
                ScheduledTaskService.EnsureOfflineIntervalTask(offlineMaxDays);
                if (!AirWatchService.IsOffline(offlineMaxDays))
                {
                    Environment.Exit(0);
                    return;
                }
                RootFrame.Navigate(typeof(hubw_locker.Views.OfflinePage));
            }
        }

        private void ConfigureLockWindowMode()
        {
            this.IsMinimizable = false;
            this.IsMaximizable = false;
            this.IsResizable = false;
            this.IsTitleBarVisible = false;
            this.IsAlwaysOnTop = true;

            AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
            AppWindow.Closing += OnAppWindowClosing;
        }

        private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            if (isLockMode && LockModeService.IsLockModeEnabled())
            {
                args.Cancel = true;
            }
        }

        private void PositionWindowRightSide()
        {
            var displayArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            var workArea = displayArea.WorkArea;

            var width = Math.Max(800, AppWindow.Size.Width);
            var height = Math.Max(620, AppWindow.Size.Height);

            var x = workArea.X + workArea.Width - width;
            var y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);

            AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(x, y, width, height));
        }

        private static string? ParseAdminSerialArg(string[] args, int adminIdx)
        {
            if (adminIdx + 1 >= args.Length)
            {
                return null;
            }

            var nextArg = args[adminIdx + 1];
            if (nextArg.Equals("--serial", StringComparison.OrdinalIgnoreCase))
            {
                return adminIdx + 2 < args.Length ? args[adminIdx + 2] : null;
            }

            return nextArg.StartsWith("--") ? null : nextArg;
        }

    }
}
