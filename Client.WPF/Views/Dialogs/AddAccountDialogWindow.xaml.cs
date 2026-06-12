using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Server.DTOs;
using Server.Helpers;

namespace Client.WPF.Views.Dialogs
{
    public partial class AddAccountDialogWindow : Window
    {
        public AddAccountDialogWindow()
        {
            InitializeComponent();
            RoleComboBox.SelectedIndex = 0;
        }

        public CreateUserAccountRequest Request { get; private set; }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            var role = (RoleComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            var normalizedEmail = ValidationHelper.NormalizeEmail(EmailTextBox.Text);
            var password = PasswordBox.Password ?? string.Empty;

            if (string.IsNullOrWhiteSpace(NameTextBox.Text) ||
                string.IsNullOrWhiteSpace(normalizedEmail) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(role))
            {
                MessageBox.Show(this, "Please complete all required fields.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidationHelper.IsValidEmailFormat(normalizedEmail))
            {
                MessageBox.Show(this, "Please enter a valid email address.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (password.Length < 8 || password.Length > 16)
            {
                MessageBox.Show(this, "Password must be between 8 and 16 characters.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Request = new CreateUserAccountRequest
            {
                Name = NameTextBox.Text.Trim(),
                Email = normalizedEmail,
                Password = password,
                Role = role
            };

            DialogResult = true;
            Close();
        }
    }
}
