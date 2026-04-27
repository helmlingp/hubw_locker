using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.VisualBasic;
using Microsoft.Extensions.Configuration;
using WinUIEx;
using hubw_locker.Services;
using hubw_locker.Views;
using hubw_locker.ViewModels;

namespace hubw_locker
{
    public partial class MainWindow : WinUIEx.WindowEx
    {
        private bool isFreezeMode;

        public MainWindow()
        {
            this.InitializeComponent();

            // setup the window properties
            this.CenterOnScreen();
            this.IsShownInSwitchers = false;
            this.ExtendsContentIntoTitleBar = true;

            // Initialize the registry service to check for command line arguments related to freeze mode or offline mode
            var registryService = new RegistryService();

            // Check command line arguments for freeze mode or offline mode
            var args = Environment.GetCommandLineArgs();
            isFreezeMode = args.Any(arg => string.Equals(arg, "--freeze", StringComparison.OrdinalIgnoreCase));
            bool isOfflineMode = args.Any(arg => string.Equals(arg, "--offline", StringComparison.OrdinalIgnoreCase));
            bool isEnableOfflineMode = args.Any(arg => string.Equals(arg, "--enableofflinemode", StringComparison.OrdinalIgnoreCase));
            isFreezeMode = isFreezeMode || FreezeModeService.IsFreezeModeEnabled();
           
            if (isFreezeMode)
            {
                FreezeModeService.EnableFreezeMode();
                ConfigureFreezeWindowMode();
                RootFrame.Navigate(typeof(hubw_locker.Views.FreezePage));
            }
            else if (isOfflineMode)
            {
                var offlineModeEnabledValue = registryService.GetRegistryKey("OfflineModeEnabled");
                var isOfflineModeEnabled = string.Equals(offlineModeEnabledValue, "1", StringComparison.Ordinal) ||
                                           string.Equals(offlineModeEnabledValue, "true", StringComparison.OrdinalIgnoreCase);
                if (!isOfflineModeEnabled)
                {
                    Environment.Exit(0);
                    return;
                }
                else if (isOfflineModeEnabled)
                {
                    RootFrame.Navigate(typeof(hubw_locker.Views.OfflinePage));
                }
            }
            else if (isEnableOfflineMode)
            {
                IConfiguration config = ConfigurationService.BuildConfiguration();
                var offlineMaxDays = config.GetValue("OfflineOptions:OfflineMaxDays", 14);
                ScheduledTaskService.EnsureOfflineIntervalTask(offlineMaxDays);
                registryService.SetRegistryKey("OfflineModeEnabled", "1");
                Application.Current.Exit();
                return;
            }
            else
            {
                RootFrame.Navigate(typeof(hubw_locker.Views.OutOfCompliancePage));
            }
        }

        private void ConfigureFreezeWindowMode()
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
            if (isFreezeMode && FreezeModeService.IsFreezeModeEnabled())
            {
                args.Cancel = true;
            }
        }

    }
}
