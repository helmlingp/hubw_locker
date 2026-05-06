using Microsoft.UI.Xaml.Media.Imaging;
using hubw_locker.Services;

namespace hubw_locker.Views
{
    public partial class OfflinePage : Page
    {
        public OfflineViewModel ViewModel { get; } = new();

        public OfflinePage()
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