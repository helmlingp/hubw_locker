using Microsoft.UI.Xaml.Controls;

namespace hubw_locker.Views
{
    public partial class OutOfCompliancePage : Page
    {
        public OutOfComplianceViewModel ViewModel { get; } = new();

        public OutOfCompliancePage()
        {
            this.InitializeComponent();

            ViewModel.ConfirmAsync = async (message) =>
            {
                var dialog = new ContentDialog
                {
                    Title = "Confirm action",
                    Content = message,
                    PrimaryButtonText = "Proceed",
                    CloseButtonText = "Skip",
                    DefaultButton = ContentDialogButton.Primary,
                    XamlRoot = this.XamlRoot,
                };
                var result = await dialog.ShowAsync();
                return result == ContentDialogResult.Primary;
            };
        }
    }
}
