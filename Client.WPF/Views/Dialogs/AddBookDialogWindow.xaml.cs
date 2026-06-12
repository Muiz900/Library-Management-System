using System.Globalization;
using System.Windows;
using Server.DTOs;

namespace Client.WPF.Views.Dialogs
{
    public partial class AddBookDialogWindow : Window
    {
        public AddBookDialogWindow()
        {
            InitializeComponent();
            InitialCopiesTextBox.Text = "1";
        }

        public CreateBookRequest Request { get; private set; }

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
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text) || string.IsNullOrWhiteSpace(AuthorTextBox.Text))
            {
                MessageBox.Show(this, "Title and author are required.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(PriceTextBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
            {
                MessageBox.Show(this, "Enter a valid price.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(InitialCopiesTextBox.Text, out var initialCopies) || initialCopies < 1)
            {
                MessageBox.Show(this, "Initial copies must be at least 1.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Request = new CreateBookRequest
            {
                Title = TitleTextBox.Text.Trim(),
                Author = AuthorTextBox.Text.Trim(),
                Isbn = IsbnTextBox.Text.Trim(),
                Price = price,
                InitialCopies = initialCopies,
                Section = SectionTextBox.Text.Trim(),
                ShelfNo = ShelfTextBox.Text.Trim()
            };

            DialogResult = true;
            Close();
        }
    }
}
