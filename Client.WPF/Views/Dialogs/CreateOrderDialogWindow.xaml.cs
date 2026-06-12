using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Client.WPF.Models;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.Views.Dialogs
{
    public partial class CreateOrderDialogWindow : Window
    {
        private readonly List<User> _suppliers;

        public CreateOrderDialogWindow(IEnumerable<User> suppliers)
        {
            Items = new DialogCollection<OrderLineInput> { new OrderLineInput() };
            _suppliers = (suppliers ?? Enumerable.Empty<User>()).ToList();

            InitializeComponent();
            
            // Set DataContext first
            DataContext = this;

            // Configure ComboBox with explicit ItemsSource
            if (SupplierComboBox != null)
            {
                SupplierComboBox.ItemsSource = _suppliers;
                
                // Set default selection if suppliers available
                if (_suppliers.Count > 0)
                {
                    SupplierComboBox.SelectedIndex = 0;
                    UpdateSupplierEmail();
                }
                else
                {
                    SupplierEmailTextBox.Text = string.Empty;
                    SupplierComboBox.IsEnabled = false;
                }
            }
        }

        private void UpdateSupplierEmail()
        {
            if (SupplierComboBox.SelectedItem is User supplier && !string.IsNullOrWhiteSpace(supplier.Email))
            {
                SupplierEmailTextBox.Text = supplier.Email;
            }
            else
            {
                SupplierEmailTextBox.Text = string.Empty;
            }
        }

        public bool HasSuppliers => _suppliers.Count > 0;

        public DialogCollection<OrderLineInput> Items { get; }

        public CreateOrderRequest Request { get; private set; }

        private void SupplierComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            UpdateSupplierEmail();
        }

        private void AddItemButton_Click(object sender, RoutedEventArgs e)
        {
            Items.Add(new OrderLineInput());
        }

        private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
        {
            var source = sender as FrameworkElement;
            var selected = source != null ? source.DataContext as OrderLineInput : null;
            if (selected == null)
            {
                return;
            }

            if (Items.Count <= 1)
            {
                MessageBox.Show(this, "An order must include at least one book.", Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Items.Remove(selected);
        }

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
            var supplier = SupplierComboBox.SelectedItem as User;
            if (supplier == null || string.IsNullOrWhiteSpace(supplier.Id))
            {
                MessageBox.Show(this, "Please select a valid supplier account.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var orderItems = new List<OrderItem>();
            foreach (var item in Items)
            {
                var title = item.Title?.Trim();
                var author = item.Author?.Trim();

                if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(author))
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(author))
                {
                    MessageBox.Show(this, "Each order row needs both title and author filled.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(item.QuantityText, out var qty) || qty < 1)
                {
                    MessageBox.Show(this, $"Invalid quantity for '{title}'. Quantity must be a valid positive integer (at least 1).", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                orderItems.Add(new OrderItem
                {
                    Title = title,
                    Author = author,
                    RequestedQuantity = qty
                });
            }

            if (orderItems.Count == 0)
            {
                MessageBox.Show(this, "An order must include at least one book.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Request = new CreateOrderRequest
            {
                SupplierId = supplier.Id,
                SupplierEmail = supplier.Email,
                SupplierName = supplier.Name,
                OrderItems = orderItems
            };

            DialogResult = true;
            Close();
        }
    }
}
