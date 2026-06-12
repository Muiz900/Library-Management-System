using System.Windows;
using Server.Helpers;

namespace Client.WPF.Views.Dialogs
{
    public partial class IssueBookDialogWindow : Window
    {
        public IssueBookDialogWindow()
        {
            InitializeComponent();
        }

        public string Email { get; private set; }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                DragMove();
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            var normalizedEmail = ValidationHelper.NormalizeEmail(EmailTextBox.Text);
            if (string.IsNullOrWhiteSpace(normalizedEmail))
            {
                MessageBox.Show(this, "Borrower email is required.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidationHelper.IsValidEmailFormat(normalizedEmail))
            {
                MessageBox.Show(this, "Please enter a valid borrower email address.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Email = normalizedEmail;
            DialogResult = true;
            Close();
        }
    }
}
