using System.Windows;
using Server.DTOs;

namespace Client.WPF.Views.Dialogs
{
    public partial class UpdatePasswordDialogWindow : Window
    {
        public UpdatePasswordDialogWindow()
        {
            InitializeComponent();
        }

        public UpdatePasswordRequest Request { get; private set; }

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
            if (string.IsNullOrWhiteSpace(CurrentPasswordBox.Password) ||
                string.IsNullOrWhiteSpace(NewPasswordBox.Password) ||
                string.IsNullOrWhiteSpace(ConfirmPasswordBox.Password))
            {
                MessageBox.Show(this, "Please complete all password fields.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Request = new UpdatePasswordRequest
            {
                CurrentPassword = CurrentPasswordBox.Password,
                NewPassword = NewPasswordBox.Password,
                ConfirmNewPassword = ConfirmPasswordBox.Password
            };

            DialogResult = true;
            Close();
        }
    }
}
