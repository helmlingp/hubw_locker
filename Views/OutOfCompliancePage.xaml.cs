namespace hubw_locker.Views
{
    public partial class OutOfCompliancePage : Page
    {
        public OutOfComplianceViewModel ViewModel { get; } = new();

        public OutOfCompliancePage()
        {
            this.InitializeComponent();

            var logoUri = Services.LogoService.TryGetOverrideLogoUri();
            if (logoUri is not null)
            {
                LogoImage.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(logoUri);
            }
        }
    }
}
