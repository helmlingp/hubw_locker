using hubw_locker.Services;
using hubw_locker.Views;
using Microsoft.UI.Xaml;

namespace hubw_locker
{
    public partial class App : Application
    {
        private MainWindow? MainWindow;

        public App()
        {
            this.InitializeComponent();
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            MainWindow ??= new MainWindow();
            MainWindow.Activate();
        }
    }
}
