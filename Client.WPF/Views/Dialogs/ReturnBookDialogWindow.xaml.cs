using System.Windows;
using System.Windows.Controls;
using Client.WPF.Models;
using Server.Helpers;

namespace Client.WPF.Views.Dialogs
{
    public partial class ReturnBookDialogWindow : Window
    {
        public ReturnBookDialogWindow()
        {
            InitializeComponent();
            OutcomeComboBox.SelectedIndex = 0;
            ConditionComboBox.SelectedIndex = 0;
        }

        public ReturnBorrowDialogResult Result { get; private set; }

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
            var outcome = (OutcomeComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "RETURNED";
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

            int? conditionAtReturn = null;
            if (outcome == "RETURNED")
            {
                if (!int.TryParse((ConditionComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString(), out var parsedCondition))
                {
                    MessageBox.Show(this, "Choose a valid return condition.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                conditionAtReturn = parsedCondition;
            }

            Result = new ReturnBorrowDialogResult
            {
                Email = normalizedEmail,
                ReturnOutcome = outcome,
                ConditionAtReturn = conditionAtReturn,
                Description = NotesTextBox.Text.Trim()
            };

            DialogResult = true;
            Close();
        }

        private void OutcomeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var outcome = (OutcomeComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "RETURNED";
            ConditionComboBox.IsEnabled = outcome == "RETURNED";
        }
    }
}
