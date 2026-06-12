using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using Client.WPF.Models;
using Client.WPF.Services.Notifications;
using Client.WPF.Services.Wcf;
using Client.WPF.Views.Dialogs;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.Services.Dialogs
{
    public interface IDialogService
    {
        bool Confirm(string title, string message);
        void ShowInfo(string title, string message);
        ChoiceDialogResult ShowChoiceDialog(string title, string message, IEnumerable<ChoiceDialogOption> options, string selectedValue);
        CreateUserAccountRequest ShowAddAccountDialog();
        UpdatePasswordRequest ShowUpdatePasswordDialog();
        CreateBookRequest ShowCreateBookDialog();
        string ShowIssueBookDialog();
        ReturnBorrowDialogResult ShowReturnBookDialog();
        CreateOrderRequest ShowCreateOrderDialog(IEnumerable<User> suppliers);
        bool ShowBookEditorDialog(Book book, IBookCatalogService books, INotificationService notifications);
        bool ShowOrderWorkflowDialog(Order order, bool canSupplierEdit, bool canSupplierMarkDelivered, bool canAdminConfirm, IOrderDataService orders, INotificationService notifications);
        void ShowBookDetails(Book book);
        void ShowFineDetails(FineRecordDto record);
        void ShowActivityLogDetails(ActivityLog log);
    }

    public sealed class DialogService : IDialogService
    {
        public bool Confirm(string title, string message)
        {
            return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        public void ShowInfo(string title, string message)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public ChoiceDialogResult ShowChoiceDialog(string title, string message, IEnumerable<ChoiceDialogOption> options, string selectedValue)
        {
            var dialog = PrepareOwnedWindow(new ChoiceDialogWindow(title, message, options, selectedValue));
            return dialog.ShowDialog() == true ? dialog.Result : null;
        }

        public CreateUserAccountRequest ShowAddAccountDialog()
        {
            var dialog = PrepareOwnedWindow(new AddAccountDialogWindow());
            return dialog.ShowDialog() == true ? dialog.Request : null;
        }

        public UpdatePasswordRequest ShowUpdatePasswordDialog()
        {
            var dialog = PrepareOwnedWindow(new UpdatePasswordDialogWindow());
            return dialog.ShowDialog() == true ? dialog.Request : null;
        }

        public CreateBookRequest ShowCreateBookDialog()
        {
            var dialog = PrepareOwnedWindow(new AddBookDialogWindow());
            return dialog.ShowDialog() == true ? dialog.Request : null;
        }

        public string ShowIssueBookDialog()
        {
            var dialog = PrepareOwnedWindow(new IssueBookDialogWindow());
            return dialog.ShowDialog() == true ? dialog.Email : null;
        }

        public ReturnBorrowDialogResult ShowReturnBookDialog()
        {
            var dialog = PrepareOwnedWindow(new ReturnBookDialogWindow());
            return dialog.ShowDialog() == true ? dialog.Result : null;
        }

        public CreateOrderRequest ShowCreateOrderDialog(IEnumerable<User> suppliers)
        {
            var dialog = PrepareOwnedWindow(new CreateOrderDialogWindow(suppliers));
            return dialog.ShowDialog() == true ? dialog.Request : null;
        }

        public bool ShowBookEditorDialog(Book book, IBookCatalogService books, INotificationService notifications)
        {
            var dialog = PrepareOwnedWindow(new BookEditorWindow(book, books, notifications));
            return dialog.ShowDialog() == true && dialog.WasChanged;
        }

        public bool ShowOrderWorkflowDialog(Order order, bool canSupplierEdit, bool canSupplierMarkDelivered, bool canAdminConfirm, IOrderDataService orders, INotificationService notifications)
        {
            var dialog = PrepareOwnedWindow(new OrderWorkflowWindow(order, canSupplierEdit, canSupplierMarkDelivered, canAdminConfirm, orders, notifications));
            return dialog.ShowDialog() == true && dialog.WasChanged;
        }

        public void ShowBookDetails(Book book)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Title: {book?.Title ?? "N/A"}");
            builder.AppendLine($"Author: {book?.Author ?? "N/A"}");
            builder.AppendLine($"ISBN: {book?.Isbn ?? "N/A"}");
            builder.AppendLine($"Price: {(book?.Price ?? 0):0.00}");
            builder.AppendLine($"Status: {book?.DisplayStatus ?? "N/A"}");
            builder.AppendLine($"Copies: {book?.TotalCopies ?? 0}");
            builder.AppendLine($"Available: {book?.AvailableCopies ?? 0}");

            if (book?.Copies != null && book.Copies.Any())
            {
                builder.AppendLine();
                builder.AppendLine("Copies:");
                foreach (var copy in book.Copies.OrderBy(item => item.CopyCode))
                {
                    builder.AppendLine($"- {copy.CopyCode}: {copy.Status}, condition {copy.ConditionLevel}, {copy.Section}/{copy.ShelfNo}");
                }
            }

            ShowDetailsDialog("Book Details", builder.ToString());
        }

        public void ShowFineDetails(FineRecordDto record)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"User: {record?.User?.Name ?? "N/A"}");
            builder.AppendLine($"Email: {record?.User?.Email ?? "N/A"}");
            builder.AppendLine($"Book: {record?.Book?.Title ?? "N/A"}");
            builder.AppendLine($"Author: {record?.Book?.Author ?? "N/A"}");
            builder.AppendLine($"Fine Type: {record?.FineType ?? "N/A"}");
            builder.AppendLine($"Total Fine: {(record?.FineAmount ?? 0):0.00}");
            builder.AppendLine($"Overdue Fine: {(record?.OverdueFine ?? 0):0.00}");
            builder.AppendLine($"Damage Fine: {(record?.DamageFine ?? 0):0.00}");
            builder.AppendLine($"Lost Fine: {(record?.LostFine ?? 0):0.00}");
            builder.AppendLine($"Paid: {(record?.IsPaid == true ? "Yes" : "No")}");
            builder.AppendLine($"Borrow ID: {record?.BorrowId ?? "N/A"}");
            builder.AppendLine($"Created: {record?.CreatedAt:dd MMM yyyy HH:mm}");

            if (record?.BorrowDate != null)
            {
                builder.AppendLine($"Borrow Date: {record.BorrowDate:dd MMM yyyy HH:mm}");
            }

            if (record?.DueDate != null)
            {
                builder.AppendLine($"Due Date: {record.DueDate:dd MMM yyyy HH:mm}");
            }

            if (record?.ReturnDate != null)
            {
                builder.AppendLine($"Return Date: {record.ReturnDate:dd MMM yyyy HH:mm}");
            }

            if (record != null && record.OverdueDays > 0)
            {
                builder.AppendLine($"Overdue Days: {record.OverdueDays}");
            }

            if (record?.PaidAt != null)
            {
                builder.AppendLine($"Paid At: {record.PaidAt:dd MMM yyyy HH:mm}");
            }

            if (!string.IsNullOrWhiteSpace(record?.PaymentMethod))
            {
                builder.AppendLine($"Payment Method: {record.PaymentMethod}");
            }

            if (record?.CollectedBy != null)
            {
                builder.AppendLine($"Collected By: {record.CollectedBy.Name} ({record.CollectedBy.Role})");
            }

            if (!string.IsNullOrWhiteSpace(record?.Metadata?.Notes))
            {
                builder.AppendLine();
                builder.AppendLine("Notes:");
                builder.AppendLine(record.Metadata.Notes);
            }

            ShowDetailsDialog("Fine Details", builder.ToString());
        }

        public void ShowActivityLogDetails(ActivityLog log)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Module: {log?.Module ?? "N/A"}");
            builder.AppendLine($"Action: {log?.Action ?? "N/A"}");
            builder.AppendLine($"Entity Type: {log?.EntityType ?? "N/A"}");
            builder.AppendLine($"Entity ID: {log?.EntityId ?? "N/A"}");
            builder.AppendLine($"Actor: {log?.PerformedBy?.Name ?? "System"} ({log?.PerformedBy?.Role ?? "system"})");
            builder.AppendLine($"Created: {log?.CreatedAt:dd MMM yyyy HH:mm}");
            builder.AppendLine($"IP Address: {log?.IpAddress ?? "N/A"}");
            builder.AppendLine($"User Agent: {log?.UserAgent ?? "N/A"}");

            ShowDetailsDialog("Activity Details", builder.ToString());
        }

        private void ShowDetailsDialog(string title, string content)
        {
            var dialog = PrepareOwnedWindow(new DetailsDialogWindow(title, content));
            dialog.ShowDialog();
        }

        private static TWindow PrepareOwnedWindow<TWindow>(TWindow window)
            where TWindow : Window
        {
            var owner = Application.Current?.MainWindow;
            if (owner != null && owner != window)
            {
                window.Owner = owner;
            }

            return window;
        }
    }
}
