namespace hubw_locker.Views
{
    /// <summary>
    /// A simple page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public partial class OutOfCompliancePage : Page
    {
        public OutOfComplianceViewModel ViewModel { get; } = new();

        public OutOfCompliancePage()
        {
            this.InitializeComponent();
        }
    }
}
