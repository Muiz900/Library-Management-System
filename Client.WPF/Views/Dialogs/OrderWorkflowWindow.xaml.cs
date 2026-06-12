using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Client.WPF.Models;
using Client.WPF.Services.Notifications;
using Client.WPF.Services.Wcf;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.Views.Dialogs
{
    public partial class OrderWorkflowWindow : Window, INotifyPropertyChanged
    {
        private readonly IOrderDataService _orders;
        private readonly INotificationService _notifications;
        private readonly Order _order;
        private bool _isWorking;

        public OrderWorkflowWindow(Order order, bool canSupplierEdit, bool canSupplierMarkDelivered, bool canAdminConfirm, IOrderDataService orders, INotificationService notifications)
        {
            _order = order;
            _orders = orders;
            _notifications = notifications;

            CanSupplierEdit = canSupplierEdit;
            CanSupplierMarkDelivered = canSupplierMarkDelivered;
            CanAdminConfirm = canAdminConfirm;
            WorkflowHintText = ResolveWorkflowHint(canSupplierEdit, canSupplierMarkDelivered, canAdminConfirm);

            Items = new DialogCollection<OrderWorkflowItem>(
                (order?.OrderItems ?? new List<OrderItem>())
                    .Select(item =>
                    {
                        var initialAvailableQuantity = canSupplierEdit
                            ? Math.Max(1, item.RequestedQuantity)
                            : Math.Max(0, item.AvailableQuantity);

                        return new OrderWorkflowItem
                        {
                            Title = item.Title,
                            Author = item.Author,
                            RequestedQuantity = item.RequestedQuantity,
                            AvailableQuantity = initialAvailableQuantity,
                            PricePerUnit = Math.Max(0, item.PricePerUnit),
                            ItemStatus = ResolveItemStatus(initialAvailableQuantity, item.ItemStatus),
                            Note = item.Note
                        };
                    }));

            InitializeComponent();
            DataContext = this;

            foreach (var item in Items)
            {
                item.PropertyChanged += Item_PropertyChanged;
            }

            OrderTitleTextBlock.Text = string.Format("Order {0}", order != null ? order.Id : "N/A");
            OrderSubtitleTextBlock.Text = string.Format(
                "Supplier: {0} ({1})",
                order != null && order.SupplierSnapshot != null ? order.SupplierSnapshot.Name ?? "N/A" : "N/A",
                order != null && order.SupplierSnapshot != null ? order.SupplierSnapshot.Email ?? "N/A" : "N/A");
            OrderStatusTextBlock.Text = OrderStatusLabel;

            SaveSupplierButton.Visibility = CanSupplierEdit ? Visibility.Visible : Visibility.Collapsed;
            MarkDeliveredButton.Visibility = CanSupplierMarkDelivered ? Visibility.Visible : Visibility.Collapsed;
            ConfirmDeliveryButton.Visibility = CanAdminConfirm ? Visibility.Visible : Visibility.Collapsed;

            RefreshPayableTotal();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public DialogCollection<OrderWorkflowItem> Items { get; }

        public bool CanSupplierEdit { get; }

        public bool CanSupplierMarkDelivered { get; }

        public bool CanAdminConfirm { get; }

        public bool HasItems => Items.Count > 0;

        public string WorkflowHintText { get; }

        public string OrderStatusKey => Normalize(_order != null ? _order.Status : string.Empty);

        public string OrderStatusLabel => ToLabel(_order != null ? _order.Status : "UNKNOWN");

        public bool IsWorking
        {
            get => _isWorking;
            private set
            {
                if (_isWorking == value)
                {
                    return;
                }

                _isWorking = value;
                OnPropertyChanged(nameof(IsWorking));
            }
        }

        public bool WasChanged { get; private set; }

        private void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(OrderWorkflowItem.AvailableQuantity) ||
                e.PropertyName == nameof(OrderWorkflowItem.PricePerUnit))
            {
                RefreshPayableTotal();
            }
        }

        private void RefreshPayableTotal()
        {
            double total = 0;
            foreach (var item in Items)
            {
                var availableQuantity = Math.Min(item.RequestedQuantity, Math.Max(0, item.AvailableQuantity));
                var pricePerUnit = Math.Max(0, item.PricePerUnit);
                item.ItemStatus = ResolveItemStatus(availableQuantity, item.ItemStatus);
                total += availableQuantity * pricePerUnit;
            }

            PayableTotalTextBlock.Text = string.Format("Payable Total: {0:0.00}", Math.Round(total, 2));
        }

        private async void SaveSupplierButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in Items)
            {
                if (item.AvailableQuantity < 0 || item.AvailableQuantity > item.RequestedQuantity)
                {
                    _notifications.ShowError("Order update blocked", string.Format("Available quantity for {0} must stay between 0 and {1}.", item.Title, item.RequestedQuantity));
                    return;
                }

                if (item.PricePerUnit < 0)
                {
                    _notifications.ShowError("Order update blocked", string.Format("Price for {0} cannot be negative.", item.Title));
                    return;
                }
            }

            await ExecuteWorkflowActionAsync(async () =>
            {
                var response = await _orders.ProcessOrderAsync(new ProcessOrderRequest
                {
                    OrderId = _order.Id,
                    OrderItems = Items.Select(item =>
                    {
                        var payload = item.ToOrderItem();
                        payload.AvailableQuantity = Math.Min(item.RequestedQuantity, Math.Max(0, item.AvailableQuantity));
                        payload.PricePerUnit = Math.Round(Math.Max(0, item.PricePerUnit), 2);
                        payload.ItemStatus = ResolveItemStatus(payload.AvailableQuantity, item.ItemStatus);
                        return payload;
                    }).ToList()
                });

                if (response.Success)
                {
                    WasChanged = true;
                    _notifications.ShowSuccess("Order processed", response.Message);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    _notifications.ShowError("Order processing failed", response.Message);
                }
            });
        }

        private async void MarkDeliveredButton_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteWorkflowActionAsync(async () =>
            {
                var response = await _orders.MarkDeliveredAsync(_order.Id);
                if (response.Success)
                {
                    WasChanged = true;
                    _notifications.ShowSuccess("Order updated", response.Message);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    _notifications.ShowError("Delivery update failed", response.Message);
                }
            });
        }

        private async void ConfirmDeliveryButton_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteWorkflowActionAsync(async () =>
            {
                var response = await _orders.ConfirmOrderAsync(_order.Id);
                if (response.Success)
                {
                    WasChanged = true;
                    _notifications.ShowSuccess("Order confirmed", response.Message);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    _notifications.ShowError("Confirmation failed", response.Message);
                }
            });
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = WasChanged;
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private async System.Threading.Tasks.Task ExecuteWorkflowActionAsync(Func<System.Threading.Tasks.Task> action)
        {
            if (IsWorking)
            {
                return;
            }

            IsWorking = true;
            SetActionButtonsEnabled(false);

            try
            {
                await action();
            }
            catch (Exception ex)
            {
                _notifications.ShowError("Order workflow failed", GetErrorMessage(ex));
            }
            finally
            {
                IsWorking = false;
                SetActionButtonsEnabled(true);
            }
        }

        private void SetActionButtonsEnabled(bool isEnabled)
        {
            SaveSupplierButton.IsEnabled = isEnabled;
            MarkDeliveredButton.IsEnabled = isEnabled;
            ConfirmDeliveryButton.IsEnabled = isEnabled;
        }

        private static string ResolveWorkflowHint(bool canSupplierEdit, bool canSupplierMarkDelivered, bool canAdminConfirm)
        {
            if (canSupplierEdit)
            {
                return "Pending orders let the supplier set price and available quantity for each requested title.";
            }

            if (canSupplierMarkDelivered)
            {
                return "Processed orders can now be marked as delivered by the supplier.";
            }

            if (canAdminConfirm)
            {
                return "Delivered orders can now be confirmed by admin to update books and copies in inventory.";
            }

            return "This order is currently view-only.";
        }

        private static string ResolveItemStatus(int availableQuantity, string existingStatus)
        {
            if (availableQuantity > 0)
            {
                return string.Equals(existingStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase)
                    ? "CONFIRMED"
                    : "AVAILABLE";
            }

            return "UNAVAILABLE";
        }

        private static string Normalize(string value)
        {
            return (value ?? string.Empty).Trim().ToLowerInvariant();
        }

        private static string ToLabel(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Unknown";
            }

            var normalized = value.Replace("_", " ").Trim().ToLowerInvariant();
            return string.Join(" ", normalized.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(token => char.ToUpperInvariant(token[0]) + token.Substring(1)));
        }

        private void OnPropertyChanged(string propertyName)
        {
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        private static string GetErrorMessage(Exception ex)
        {
            var baseException = ex != null ? ex.GetBaseException() : null;
            if (baseException != null && !string.IsNullOrWhiteSpace(baseException.Message))
            {
                return baseException.Message;
            }

            return "An unexpected error interrupted the requested action.";
        }
    }
}
