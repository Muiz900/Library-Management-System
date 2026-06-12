using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Client.WPF.Models;
using Client.WPF.Services.Notifications;
using Client.WPF.Services.Wcf;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.Views.Dialogs
{
    public partial class BookEditorWindow : Window
    {
        private readonly IBookCatalogService _books;
        private readonly INotificationService _notifications;
        private readonly Book _book;

        public BookEditorWindow(Book book, IBookCatalogService books, INotificationService notifications)
        {
            InitializeComponent();
            _book = book;
            _books = books;
            _notifications = notifications;

            TitleTextBox.Text = book?.Title ?? string.Empty;
            AuthorTextBox.Text = book?.Author ?? string.Empty;
            IsbnTextBox.Text = book?.Isbn ?? string.Empty;
            PriceTextBox.Text = (book?.Price ?? 0).ToString("0.00", CultureInfo.InvariantCulture);
            AddConditionComboBox.SelectedIndex = 0;

            Copies = new DialogCollection<CopyEditorItem>(CloneCopies(book?.Copies));
            DataContext = this;
        }

        public DialogCollection<CopyEditorItem> Copies { get; }

        public bool WasChanged { get; private set; }

        private static IEnumerable<CopyEditorItem> CloneCopies(IEnumerable<Copy> source)
        {
            return (source ?? Enumerable.Empty<Copy>()).Select(copy => new CopyEditorItem
            {
                Id = copy.Id,
                CopyCode = copy.CopyCode,
                ConditionLevel = copy.ConditionLevel,
                Status = copy.Status,
                Section = copy.Section,
                ShelfNo = copy.ShelfNo
            });
        }

        private async void SaveBookButton_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteBookActionAsync(async () =>
            {
                if (!double.TryParse(PriceTextBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                {
                    _notifications.ShowError("Book update blocked", "Enter a valid price.");
                    return;
                }

                var response = await _books.UpdateBookAsync(new UpdateBookRequest
                {
                    Id = _book.Id,
                    Title = TitleTextBox.Text.Trim(),
                    Author = AuthorTextBox.Text.Trim(),
                    Isbn = IsbnTextBox.Text.Trim(),
                    Price = price
                });

                if (response.Success)
                {
                    WasChanged = true;
                    _notifications.ShowSuccess("Book updated", response.Message);
                }
                else
                {
                    _notifications.ShowError("Book update failed", response.Message);
                }
            }, "Book update failed");
        }

        private async void AddCopiesButton_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteBookActionAsync(async () =>
            {
                if (!int.TryParse(AddCountTextBox.Text, out var count) || count < 1)
                {
                    _notifications.ShowError("Copy add blocked", "Count must be at least 1.");
                    return;
                }

                if (!int.TryParse((AddConditionComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString(), out var conditionLevel))
                {
                    _notifications.ShowError("Copy add blocked", "Choose a valid condition.");
                    return;
                }

                var response = await _books.AddBookCopiesAsync(new AddBookCopiesRequest
                {
                    BookId = _book.Id,
                    Count = count,
                    ConditionLevel = conditionLevel,
                    Section = AddSectionTextBox.Text.Trim(),
                    ShelfNo = AddShelfTextBox.Text.Trim()
                });

                if (response.Success)
                {
                    WasChanged = true;
                    if (response.Book != null && response.Book.Copies != null)
                    {
                        ReplaceCopies(response.Book.Copies);
                    }
                    AddCountTextBox.Text = "1";
                    AddSectionTextBox.Text = string.Empty;
                    AddShelfTextBox.Text = string.Empty;
                    _notifications.ShowSuccess("Copies added", response.Message);
                }
                else
                {
                    _notifications.ShowError("Copy add failed", response.Message);
                }
            }, "Copy add failed");
        }

        private async void SaveCopyButton_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteBookActionAsync(async () =>
            {
                var copy = (sender as FrameworkElement)?.Tag as CopyEditorItem;
                if (copy == null)
                {
                    return;
                }

                var conditionResponse = await _books.UpdateCopyConditionAsync(new UpdateCopyConditionRequest
                {
                    CopyId = copy.Id,
                    ConditionLevel = copy.ConditionLevel,
                    Status = (copy.Status ?? string.Empty).Trim().ToUpperInvariant()
                });

                if (!conditionResponse.Success)
                {
                    _notifications.ShowError("Copy update failed", conditionResponse.Message);
                    return;
                }

                var locationResponse = await _books.UpdateCopyLocationAsync(new UpdateCopyLocationRequest
                {
                    CopyId = copy.Id,
                    Section = copy.Section,
                    ShelfNo = copy.ShelfNo
                });

                if (!locationResponse.Success)
                {
                    _notifications.ShowError("Copy update failed", locationResponse.Message);
                    return;
                }

                ApplyCopySnapshot(copy, locationResponse.Copy ?? conditionResponse.Copy);
                WasChanged = true;
                _notifications.ShowSuccess("Copy updated", locationResponse.Message);
            }, "Copy update failed");
        }

        private async void DeleteCopyButton_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteBookActionAsync(async () =>
            {
                var copy = (sender as FrameworkElement)?.Tag as CopyEditorItem;
                if (copy == null)
                {
                    return;
                }

                if (MessageBox.Show(this, $"Delete copy {copy.CopyCode}?", Title, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                {
                    return;
                }

                var response = await _books.DeleteBookCopyAsync(copy.Id);
                if (!response.Success)
                {
                    _notifications.ShowError("Copy delete failed", response.Message);
                    return;
                }

                WasChanged = true;
                if (response.BookDeleted)
                {
                    Copies.Clear();
                    _notifications.ShowSuccess("Book deleted", response.Message);
                    DialogResult = true;
                    Close();
                    return;
                }

                Copies.Remove(copy);
                _notifications.ShowSuccess("Copy deleted", response.Message);
            }, "Copy delete failed");
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = WasChanged;
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                DragMove();
            }
        }

        private async Task ExecuteBookActionAsync(Func<Task> action, string failureTitle)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                _notifications.ShowError(failureTitle, GetErrorMessage(ex));
            }
        }

        private void ReplaceCopies(IEnumerable<Copy> copies)
        {
            Copies.Clear();
            foreach (var copy in CloneCopies(copies).OrderBy(item => item.CopyCode ?? string.Empty))
            {
                Copies.Add(copy);
            }
        }

        private static void ApplyCopySnapshot(CopyEditorItem target, Copy source)
        {
            if (target == null || source == null)
            {
                return;
            }

            target.CopyCode = source.CopyCode;
            target.ConditionLevel = source.ConditionLevel;
            target.Status = source.Status;
            target.Section = source.Section;
            target.ShelfNo = source.ShelfNo;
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
