namespace hubw_locker.Views
{
    public partial class OfflinePage : Page
    {
        public OfflineViewModel ViewModel { get; } = new();

        public OfflinePage()
        {
            this.InitializeComponent();
        }
    }
}