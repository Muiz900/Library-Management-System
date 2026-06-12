using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Client.WPF.Models;

namespace Client.WPF.Views.Dialogs
{
    public partial class ChoiceDialogWindow : Window
    {
        public ChoiceDialogWindow(string title, string message, IEnumerable<ChoiceDialogOption> options, string selectedValue)
        {
            InitializeComponent();
            Title = title;
            MessageTextBlock.Text = message;
            OptionsComboBox.ItemsSource = (options ?? Enumerable.Empty<ChoiceDialogOption>()).ToList();
            OptionsComboBox.SelectedValue = selectedValue;

            if (OptionsComboBox.SelectedItem == null && OptionsComboBox.Items.Count > 0)
            {
                OptionsComboBox.SelectedIndex = 0;
            }
        }

        public ChoiceDialogResult Result { get; private set; }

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
            var selected = OptionsComboBox.SelectedItem as ChoiceDialogOption;
            if (selected == null)
            {
                MessageBox.Show(this, "Please choose an option first.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Result = new ChoiceDialogResult
            {
                Value = selected.Value,
                Label = selected.Label
            };

            DialogResult = true;
            Close();
        }
    }
}
