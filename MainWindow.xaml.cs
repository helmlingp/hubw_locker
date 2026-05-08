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

            // setup the window properties
            this.CenterOnScreen();
            this.IsShownInSwitchers = false;
            this.ExtendsContentIntoTitleBar = true;

            // Check command line arguments for lock/compliance/offline modes
            var args = Environment.GetCommandLineArgs();
            isLockMode = args.Any(arg => string.Equals(arg, "--lock", StringComparison.OrdinalIgnoreCase));
            bool isComplianceMode = args.Any(arg => string.Equals(arg, "--compliance", StringComparison.OrdinalIgnoreCase));
            isLockMode = isLockMode || LockModeService.IsLockModeEnabled();
           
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

    }
}
