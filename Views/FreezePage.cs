namespace hubw_locker.Views
{
    /// <summary>
    /// A simple page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public partial class FreezePage : Page
    {
        public FreezeViewModel ViewModel { get; } = new();

        public FreezePage()
        {
            this.InitializeComponent();
        }

        private void UnlockCodeTextBox_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if (e.Key != Windows.System.VirtualKey.Enter)
            {
                return;
            }

            if (ViewModel.UnlockActionCommand.CanExecute(UnlockCodeTextBox.Text))
            {
                ViewModel.UnlockActionCommand.Execute(UnlockCodeTextBox.Text);
                e.Handled = true;
            }
        }

    }
}
