using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using Client.WPF.Infrastructure;
using Client.WPF.Models;
using Client.WPF.Services.Dialogs;
using Client.WPF.Services.Notifications;
using Client.WPF.Services.Wcf;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.ViewModels
{
    public sealed class DashboardViewModel : BaseViewModel
    {
        private readonly IAppSession _session;
        private readonly IUserDirectoryService _users;
        private readonly IBookCatalogService _books;
        private readonly IOrderDataService _orders;
        private readonly IBorrowDataService _borrows;
        private readonly IReservationDataService _reservations;
        private readonly IFineDataService _fines;
        private readonly IActivityLogDataService _logs;

        public DashboardViewModel(
            IAppSession session,
            IUserDirectoryService users,
            IBookCatalogService books,
            IOrderDataService orders,
            IBorrowDataService borrows,
            IReservationDataService reservations,
            IFineDataService fines,
            IActivityLogDataService logs)
        {
            _session = session;
            _users = users;
            _books = books;
            _orders = orders;
            _borrows = borrows;
            _reservations = reservations;
            _fines = fines;
            _logs = logs;

            DisplayName = "Dashboard";
            Subtitle = "High-visibility dashboard with role-aware cards, operational telemetry, and enterprise analytics.";
            Metrics = new ObservableCollection<DashboardMetricCard>();
            TrendBars = new ObservableCollection<DashboardBar>();
            FeedItems = new ObservableCollection<string>();
        }

        public ObservableCollection<DashboardMetricCard> Metrics { get; }

        public ObservableCollection<DashboardBar> TrendBars { get; }

        public ObservableCollection<string> FeedItems { get; }

        public bool IsAdmin => ViewModelCollectionHelpers.Normalize(_session.Role) == "admin";

        public override async Task LoadAsync()
        {
            IsBusy = true;

            try
            {
                var role = ViewModelCollectionHelpers.Normalize(_session.Role);
                Metrics.Clear();
                TrendBars.Clear();
                FeedItems.Clear();

                if (role == "admin")
                {
                    var users = await _users.GetUsersAsync();
                    var orders = await _orders.GetOrdersAsync(true);
                    var fines = await _fines.GetFinesAsync(false);
                    var logs = await _logs.GetLogsAsync(string.Empty, string.Empty, string.Empty, string.Empty, 8);

                    AddMetric("Total Users", users.Count.ToString(), "Registered accounts");
                    AddMetric("Pending Orders", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "pending").ToString(), "Awaiting supplier action");
                    AddMetric("Outstanding Fines", fines.Count.ToString(), "Open collection items");
                    AddMetric("Recent Activities", logs.Count.ToString(), "Recent actions");

                    AddTrend("Librarians", users.Count(user => ViewModelCollectionHelpers.Normalize(user.Role) == "librarian"));
                    AddTrend("Assistants", users.Count(user => ViewModelCollectionHelpers.Normalize(user.Role) == "librarianassistant"));
                    AddTrend("Suppliers", users.Count(user => ViewModelCollectionHelpers.Normalize(user.Role) == "supplier"));
                    AddTrend("Members", users.Count(user => ViewModelCollectionHelpers.Normalize(user.Role) == "user"));

                    // Add order status breakdown alongside user roles
                    var ordersPending = orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "pending");
                    AddTrend("Orders - Pending", ordersPending);
                    AddTrend("Orders - Processed", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "processed"));
                    AddTrend("Orders - Delivered", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "delivered"));
                    AddTrend("Orders - Confirmed", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "confirmed"));

                    foreach (var log in logs.OrderByDescending(item => item.CreatedAt).Take(5))
                    {
                        FeedItems.Add($"{log.Module}: {log.Action} by {(log.PerformedBy?.Name ?? "System")}");
                    }
                }
                else if (role == "supplier")
                {
                    var orders = await _orders.GetOrdersAsync(false);
                    AddMetric("Assigned Orders", orders.Count.ToString(), "Orders visible to this supplier");
                    AddMetric("Pending", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "pending").ToString(), "Awaiting supplier update");
                    AddMetric("Delivered", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "delivered").ToString(), "Awaiting admin confirmation");
                    AddMetric("Revenue", orders.Sum(order => order.PayableTotal).ToString("0.00", CultureInfo.InvariantCulture), "Current payable total");

                    AddTrend("Pending", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "pending"));
                    AddTrend("Processed", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "processed"));
                    AddTrend("Delivered", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "delivered"));
                    AddTrend("Confirmed", orders.Count(order => ViewModelCollectionHelpers.Normalize(order.Status) == "confirmed"));

                    foreach (var order in orders.OrderByDescending(item => item.UpdatedAt).Take(5))
                    {
                        FeedItems.Add($"{order.Status} - {order.OrderItems?.Count ?? 0} line items - {order.PayableTotal:0.00}");
                    }
                }
                else if (role == "user")
                {
                    var borrows = await _borrows.GetBorrowsAsync(true);
                    var reservations = await _reservations.GetReservationsAsync(true);
                    var fines = await _fines.GetFinesAsync(true);

                    AddMetric("Borrowed", borrows.Count.ToString(), "Records linked to your account");
                    AddMetric("Active Reservations", reservations.Count(item => !ViewModelCollectionHelpers.IsClosedReservation(item.Status)).ToString(), "Pending and reserved rows");
                    AddMetric("Outstanding Fines", fines.Count(item => !item.IsPaid).ToString(), "Rows needing payment");
                    AddMetric("Balance", fines.Where(item => !item.IsPaid).Sum(item => item.FineAmount).ToString("0.00", CultureInfo.InvariantCulture), "Current payable amount");

                    AddTrend("Borrowed", borrows.Count);
                    AddTrend("Overdue", borrows.Count(ViewModelCollectionHelpers.IsOverdueBorrow));
                    AddTrend("Reserved", reservations.Count(item => !ViewModelCollectionHelpers.IsClosedReservation(item.Status)));
                    AddTrend("Paid", fines.Count(item => item.IsPaid));

                    foreach (var borrow in borrows.OrderBy(item => item.DueDate).Take(5))
                    {
                        FeedItems.Add($"{borrow.BookSnapshot?.Title ?? "Unknown"} due {borrow.DueDate:dd MMM}");
                    }
                }
                else
                {
                    var books = await _books.GetBooksAsync();
                    var borrows = await _borrows.GetBorrowsAsync(false);
                    var reservations = await _reservations.GetReservationsAsync(false);
                    var fines = await _fines.GetFinesAsync(false);

                    AddMetric("Books", books.Count.ToString(), "Catalog titles");
                    AddMetric("Borrows", borrows.Count.ToString(), "Visible circulation records");
                    AddMetric("Reservations", reservations.Count.ToString(), "Reservation queue size");
                    AddMetric("Fines", fines.Count.ToString(), "Outstanding fine rows");

                    AddTrend("Available", books.Count(book => ViewModelCollectionHelpers.Normalize(book.DisplayStatus) == "available"));
                    AddTrend("Unavailable", books.Count(book => ViewModelCollectionHelpers.Normalize(book.DisplayStatus) == "unavailable"));
                    AddTrend("Reserved", books.Count(book => ViewModelCollectionHelpers.Normalize(book.DisplayStatus) == "reserved"));
                    AddTrend("Active", borrows.Count(item => ViewModelCollectionHelpers.Normalize(item.Status) == "active"));

                    foreach (var borrow in borrows.OrderByDescending(item => item.UpdatedAt).Take(5))
                    {
                        FeedItems.Add($"{borrow.UserSnapshot?.Name ?? "Member"} - {borrow.BookSnapshot?.Title ?? "Unknown"} - {borrow.Status}");
                    }
                }

                NormalizeTrends();
                StatusMessage = "Dashboard synchronized with WCF services.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void AddMetric(string title, string value, string caption)
        {
            Metrics.Add(new DashboardMetricCard
            {
                Title = title,
                Value = value,
                Caption = caption
            });
        }

        private void AddTrend(string label, double value)
        {
            TrendBars.Add(new DashboardBar
            {
                Label = label,
                Value = value
            });
        }

        private void NormalizeTrends()
        {
            var max = Math.Max(1, TrendBars.Select(item => item.Value).DefaultIfEmpty(1).Max());
            foreach (var bar in TrendBars)
            {
                bar.Maximum = max;
            }
        }
    }

    public sealed class BooksViewModel : BaseViewModel
    {
        private readonly IAppSession _session;
        private readonly IBookCatalogService _books;
        private readonly IBorrowDataService _borrows;
        private readonly IDialogService _dialogs;
        private readonly INotificationService _notifications;
        private string _titleFilter;
        private string _authorFilter;
        private string _isbnFilter;
        private string _locationFilter;
        private string _availabilityFilter;
        private string _draftTitleFilter;
        private string _draftAuthorFilter;
        private string _draftIsbnFilter;
        private string _draftLocationFilter;
        private string _draftAvailabilityFilter;
        private int _totalBooksCount;
        private int _availableBooksCount;
        private int _unavailableBooksCount;
        private int _reservedBooksCount;
        private int _visibleBooksCount;
        private bool _hasAnyBooks;
        private bool _hasVisibleBooks;
        private string _emptyStateTitle;
        private string _emptyStateDescription;

        public BooksViewModel(
            IAppSession session,
            IBookCatalogService books,
            IBorrowDataService borrows,
            IDialogService dialogs,
            INotificationService notifications)
        {
            _session = session;
            _books = books;
            _borrows = borrows;
            _dialogs = dialogs;
            _notifications = notifications;

            DisplayName = IsLibraryUser ? "Books" : "Book Management";
            Subtitle = IsLibraryUser
                ? "Browse books and reserve unavailable titles."
                : "Manage catalog, circulation, and copy-level operations.";

            Items = new ObservableCollection<Book>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterBook;

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ResetAndRefreshCommand = new AsyncRelayCommand(ResetAndRefreshAsync);
            ApplyFiltersCommand = new RelayCommand(ApplyFilters);
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            AddBookCommand = new AsyncRelayCommand(AddBookAsync, () => IsStaff);
            ViewDetailsCommand = new RelayCommand(parameter => ShowDetails(parameter as Book), parameter => parameter is Book);
            IssueBookCommand = new AsyncRelayCommand(IssueBookAsync, parameter => IsStaff && parameter is Book);
            ReturnBookCommand = new AsyncRelayCommand(ReturnBookAsync, parameter => IsStaff && parameter is Book);
            EditBookCommand = new AsyncRelayCommand(EditBookAsync, parameter => IsStaff && parameter is Book);
            DeleteBookCommand = new AsyncRelayCommand(DeleteBookAsync, parameter => CanDeleteBooks && parameter is Book);
            ReserveCommand = new AsyncRelayCommand(ReserveAsync, parameter => CanReserveBook(parameter as Book));

            EmptyStateTitle = "No books found";
            EmptyStateDescription = IsLibraryUser
                ? "Try adjusting the title or author filters to broaden the catalog search."
                : "Add a book or adjust the catalog filters to view more inventory rows.";
        }

        public ObservableCollection<Book> Items { get; }

        public ICollectionView ItemsView { get; }

        public bool IsLibraryUser => ViewModelCollectionHelpers.Normalize(_session.Role) == "user";

        public bool IsStaff => ViewModelCollectionHelpers.IsStaffRole(_session.Role);

        public bool IsLibrarianAssistant => ViewModelCollectionHelpers.Normalize(_session.Role) == "librarianassistant";

        public bool CanDeleteBooks => ViewModelCollectionHelpers.Normalize(_session.Role) == "librarian";

        public bool ShowIsbnFilter => !IsLibraryUser;

        public bool ShowLocationFilter => IsLibrarianAssistant;

        public bool ShowAvailabilityFilter => !IsLibraryUser;

        public string DraftTitleFilter
        {
            get => _draftTitleFilter;
            set => SetProperty(ref _draftTitleFilter, value);
        }

        public string DraftAuthorFilter
        {
            get => _draftAuthorFilter;
            set => SetProperty(ref _draftAuthorFilter, value);
        }

        public string DraftIsbnFilter
        {
            get => _draftIsbnFilter;
            set => SetProperty(ref _draftIsbnFilter, value);
        }

        public string DraftLocationFilter
        {
            get => _draftLocationFilter;
            set => SetProperty(ref _draftLocationFilter, value);
        }

        public string DraftAvailabilityFilter
        {
            get => _draftAvailabilityFilter;
            set => SetProperty(ref _draftAvailabilityFilter, value);
        }

        public int TotalBooksCount
        {
            get => _totalBooksCount;
            private set => SetProperty(ref _totalBooksCount, value);
        }

        public int AvailableBooksCount
        {
            get => _availableBooksCount;
            private set => SetProperty(ref _availableBooksCount, value);
        }

        public int UnavailableBooksCount
        {
            get => _unavailableBooksCount;
            private set => SetProperty(ref _unavailableBooksCount, value);
        }

        public int ReservedBooksCount
        {
            get => _reservedBooksCount;
            private set => SetProperty(ref _reservedBooksCount, value);
        }

        public int VisibleBooksCount
        {
            get => _visibleBooksCount;
            private set => SetProperty(ref _visibleBooksCount, value);
        }

        public bool HasAnyBooks
        {
            get => _hasAnyBooks;
            private set => SetProperty(ref _hasAnyBooks, value);
        }

        public bool HasVisibleBooks
        {
            get => _hasVisibleBooks;
            private set => SetProperty(ref _hasVisibleBooks, value);
        }

        public string EmptyStateTitle
        {
            get => _emptyStateTitle;
            private set => SetProperty(ref _emptyStateTitle, value);
        }

        public string EmptyStateDescription
        {
            get => _emptyStateDescription;
            private set => SetProperty(ref _emptyStateDescription, value);
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand ResetAndRefreshCommand { get; }

        public RelayCommand ApplyFiltersCommand { get; }

        public RelayCommand ClearFiltersCommand { get; }

        public AsyncRelayCommand AddBookCommand { get; }

        public RelayCommand ViewDetailsCommand { get; }

        public AsyncRelayCommand IssueBookCommand { get; }

        public AsyncRelayCommand ReturnBookCommand { get; }

        public AsyncRelayCommand EditBookCommand { get; }

        public AsyncRelayCommand DeleteBookCommand { get; }

        public AsyncRelayCommand ReserveCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var books = await _books.GetBooksAsync();
                ViewModelCollectionHelpers.ReplaceCollection(Items, books.OrderBy(item => item.Title));
                ItemsView.Refresh();
                RecalculatePresentationState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ResetAndRefreshAsync()
        {
            ClearFilters();
            await LoadAsync();
        }

        private void ApplyFilters()
        {
            _titleFilter = (DraftTitleFilter ?? string.Empty).Trim();
            _authorFilter = (DraftAuthorFilter ?? string.Empty).Trim();
            _isbnFilter = (DraftIsbnFilter ?? string.Empty).Trim();
            _locationFilter = (DraftLocationFilter ?? string.Empty).Trim();
            _availabilityFilter = ViewModelCollectionHelpers.Normalize(DraftAvailabilityFilter);
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ClearFilters()
        {
            _titleFilter = string.Empty;
            _authorFilter = string.Empty;
            _isbnFilter = string.Empty;
            _locationFilter = string.Empty;
            _availabilityFilter = string.Empty;
            DraftTitleFilter = string.Empty;
            DraftAuthorFilter = string.Empty;
            DraftIsbnFilter = string.Empty;
            DraftLocationFilter = string.Empty;
            DraftAvailabilityFilter = string.Empty;
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private async Task AddBookAsync()
        {
            var request = _dialogs.ShowCreateBookDialog();
            if (request == null)
            {
                return;
            }

            var response = await _books.CreateBookAsync(request);
            if (response.Success)
            {
                _notifications.ShowSuccess("Book created", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Book creation failed", response.Message);
            }
        }

        private void ShowDetails(Book book)
        {
            if (book == null)
            {
                return;
            }

            _dialogs.ShowBookDetails(book);
        }

        private async Task IssueBookAsync(object parameter)
        {
            var book = parameter as Book;
            if (book == null)
            {
                return;
            }

            var email = _dialogs.ShowIssueBookDialog();
            if (string.IsNullOrWhiteSpace(email))
            {
                return;
            }

            var response = await _borrows.RecordBorrowAsync(book.Id, email);
            if (response.Success)
            {
                _notifications.ShowSuccess("Book issued", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Issue blocked", response.Message);
            }
        }

        private async Task ReturnBookAsync(object parameter)
        {
            var book = parameter as Book;
            if (book == null)
            {
                return;
            }

            var request = _dialogs.ShowReturnBookDialog();
            if (request == null)
            {
                return;
            }

            var response = await _borrows.ReturnBorrowAsync(new UpdateBorrowRecordRequest
            {
                BookId = book.Id,
                Email = request.Email,
                ReturnOutcome = request.ReturnOutcome,
                ConditionAtReturn = request.ConditionAtReturn,
                Description = request.Description
            });

            if (response.Success)
            {
                var message = response.Message;
                if (response.Fine != null && response.Fine.Total > 0)
                {
                    message = string.Format("{0} Fine total: {1:0.00}.", message, response.Fine.Total);
                }

                _notifications.ShowSuccess("Return processed", message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Return blocked", response.Message);
            }
        }

        private async Task EditBookAsync(object parameter)
        {
            var book = parameter as Book;
            if (book == null)
            {
                return;
            }

            var wasChanged = _dialogs.ShowBookEditorDialog(book, _books, _notifications);
            if (wasChanged)
            {
                await LoadAsync();
            }
        }

        private async Task DeleteBookAsync(object parameter)
        {
            var book = parameter as Book;
            if (book == null)
            {
                return;
            }

            if (!_dialogs.Confirm("Delete Book", string.Format("Delete {0} and all related copies?", book.Title)))
            {
                return;
            }

            var response = await _books.DeleteBookAsync(book.Id);
            if (response.Success)
            {
                _notifications.ShowSuccess("Book deleted", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Deletion failed", response.Message);
            }
        }

        private async Task ReserveAsync(object parameter)
        {
            var book = parameter as Book;
            if (book == null)
            {
                return;
            }

            if (ViewModelCollectionHelpers.Normalize(book.DisplayStatus) == "available")
            {
                _notifications.ShowInfo("Reservation unavailable", "Available books can be borrowed directly from the library.");
                return;
            }

            var response = await _books.ReserveBookAsync(book.Id);
            if (response.Success)
            {
                _notifications.ShowSuccess("Reservation created", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowWarning("Reservation blocked", response.Message);
            }
        }

        private bool FilterBook(object parameter)
        {
            var book = parameter as Book;
            if (book == null)
            {
                return false;
            }

            var title = TitleFilter.Trim().ToLowerInvariant();
            var author = AuthorFilter.Trim().ToLowerInvariant();
            var isbn = IsbnFilter.Trim().ToLowerInvariant();
            var location = LocationFilter.Trim().ToLowerInvariant();
            var availability = AvailabilityFilter;
            var copies = book.Copies ?? Enumerable.Empty<Copy>();
            var locationBlob = string.Join(
                " ",
                copies.Select(copy => string.Format(
                    "{0} {1} {2} {3}",
                    copy.CopyCode,
                    copy.Section,
                    copy.ShelfNo,
                    copy.Status))).ToLowerInvariant();

            var matchesTitle = title.Length == 0 || (book.Title ?? string.Empty).ToLowerInvariant().Contains(title);
            var matchesAuthor = author.Length == 0 || (book.Author ?? string.Empty).ToLowerInvariant().Contains(author);
            var matchesIsbn = isbn.Length == 0 || (book.Isbn ?? string.Empty).ToLowerInvariant().Contains(isbn);
            var matchesLocation = location.Length == 0 || locationBlob.Contains(location);
            var matchesAvailability = availability.Length == 0 || ViewModelCollectionHelpers.Normalize(book.DisplayStatus) == availability;

            return matchesTitle
                && matchesAuthor
                && matchesIsbn
                && matchesLocation
                && matchesAvailability;
        }

        private bool CanReserveBook(Book book)
        {
            return IsLibraryUser && book != null && ViewModelCollectionHelpers.Normalize(book.DisplayStatus) != "available";
        }

        private string TitleFilter => _titleFilter ?? string.Empty;

        private string AuthorFilter => _authorFilter ?? string.Empty;

        private string IsbnFilter => _isbnFilter ?? string.Empty;

        private string LocationFilter => _locationFilter ?? string.Empty;

        private string AvailabilityFilter => _availabilityFilter ?? string.Empty;

        private void RecalculatePresentationState()
        {
            TotalBooksCount = Items.Count;
            AvailableBooksCount = Items.Count(item => ViewModelCollectionHelpers.Normalize(item.DisplayStatus) == "available");
            UnavailableBooksCount = Items.Count(item => ViewModelCollectionHelpers.Normalize(item.DisplayStatus) == "unavailable");
            ReservedBooksCount = Items.Count(item => ViewModelCollectionHelpers.Normalize(item.DisplayStatus) == "reserved");
            VisibleBooksCount = Items.Count(FilterBookRow);
            HasAnyBooks = TotalBooksCount > 0;
            HasVisibleBooks = VisibleBooksCount > 0;

            if (!HasAnyBooks)
            {
                EmptyStateTitle = "No books available yet";
                EmptyStateDescription = IsLibraryUser
                    ? "Catalog titles connected to the WCF book service will appear here once inventory is added."
                    : "Add a book through the WPF catalog workspace to begin managing inventory.";
            }
            else if (!HasVisibleBooks)
            {
                EmptyStateTitle = "No matching books";
                EmptyStateDescription = "Try broadening the title, author, ISBN, or availability filters.";
            }
            else
            {
                EmptyStateTitle = string.Empty;
                EmptyStateDescription = string.Empty;
            }

            StatusMessage = HasAnyBooks
                ? string.Format(
                    "Showing {0} of {1} titles. Available: {2}. Unavailable: {3}. Reserved: {4}.",
                    VisibleBooksCount,
                    TotalBooksCount,
                    AvailableBooksCount,
                    UnavailableBooksCount,
                    ReservedBooksCount)
                : "Catalog titles connected to the WCF book service will appear here once inventory is available.";
        }

        private bool FilterBookRow(Book book)
        {
            return FilterBook(book);
        }
    }

    public sealed class UsersViewModel : BaseViewModel
    {
        private static readonly ChoiceDialogOption[] AssignableRoles =
        {
            new ChoiceDialogOption { Value = "librarian", Label = "Librarian" },
            new ChoiceDialogOption { Value = "librarianAssistant", Label = "Librarian Assistant" },
            new ChoiceDialogOption { Value = "supplier", Label = "Supplier" }
        };

        private readonly IAppSession _session;
        private readonly IUserDirectoryService _users;
        private readonly IDialogService _dialogs;
        private readonly INotificationService _notifications;
        private string _searchText;
        private string _roleFilter;
        private string _statusFilter;
        private string _draftSearchText;
        private string _draftRoleFilter;
        private string _draftStatusFilter;
        private int _totalAccountsCount;
        private int _activeAccountsCount;
        private int _adminAccountsCount;
        private int _librarianAccountsCount;
        private int _visibleAccountsCount;
        private bool _hasAnyUsers;
        private bool _hasVisibleUsers;
        private string _emptyStateTitle;
        private string _emptyStateDescription;

        public UsersViewModel(IAppSession session, IUserDirectoryService users, IDialogService dialogs, INotificationService notifications)
        {
            _session = session;
            _users = users;
            _dialogs = dialogs;
            _notifications = notifications;

            DisplayName = "Registered Users";
            Subtitle = "Manage user roles, account state, and account lifecycle.";
            Items = new ObservableCollection<UserDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterUser;

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ResetAndRefreshCommand = new AsyncRelayCommand(ResetAndRefreshAsync);
            ApplyFiltersCommand = new RelayCommand(ApplyFilters);
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            CreateAccountCommand = new AsyncRelayCommand(CreateAccountAsync);
            ChangeRoleCommand = new AsyncRelayCommand(ChangeRoleAsync, parameter => parameter is UserDisplayRow row && row.CanManageRole);
            ToggleStatusCommand = new AsyncRelayCommand(ToggleStatusAsync, parameter => parameter is UserDisplayRow row && row.CanToggleStatus);
            DeleteUserCommand = new AsyncRelayCommand(DeleteUserAsync, parameter => parameter is UserDisplayRow row && row.CanDelete);

            EmptyStateTitle = "No registered accounts";
            EmptyStateDescription = "Create staff and supplier accounts to start managing the library workspace.";
        }

        public ObservableCollection<UserDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public string DraftSearchText
        {
            get => _draftSearchText;
            set => SetProperty(ref _draftSearchText, value);
        }

        public string DraftRoleFilter
        {
            get => _draftRoleFilter;
            set => SetProperty(ref _draftRoleFilter, value);
        }

        public string DraftStatusFilter
        {
            get => _draftStatusFilter;
            set => SetProperty(ref _draftStatusFilter, value);
        }

        public int TotalAccountsCount
        {
            get => _totalAccountsCount;
            private set => SetProperty(ref _totalAccountsCount, value);
        }

        public int ActiveAccountsCount
        {
            get => _activeAccountsCount;
            private set => SetProperty(ref _activeAccountsCount, value);
        }

        public int AdminAccountsCount
        {
            get => _adminAccountsCount;
            private set => SetProperty(ref _adminAccountsCount, value);
        }

        public int LibrarianAccountsCount
        {
            get => _librarianAccountsCount;
            private set => SetProperty(ref _librarianAccountsCount, value);
        }

        public int VisibleAccountsCount
        {
            get => _visibleAccountsCount;
            private set => SetProperty(ref _visibleAccountsCount, value);
        }

        public bool HasAnyUsers
        {
            get => _hasAnyUsers;
            private set => SetProperty(ref _hasAnyUsers, value);
        }

        public bool HasVisibleUsers
        {
            get => _hasVisibleUsers;
            private set => SetProperty(ref _hasVisibleUsers, value);
        }

        public string EmptyStateTitle
        {
            get => _emptyStateTitle;
            private set => SetProperty(ref _emptyStateTitle, value);
        }

        public string EmptyStateDescription
        {
            get => _emptyStateDescription;
            private set => SetProperty(ref _emptyStateDescription, value);
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand ResetAndRefreshCommand { get; }

        public RelayCommand ApplyFiltersCommand { get; }

        public RelayCommand ClearFiltersCommand { get; }

        public AsyncRelayCommand CreateAccountCommand { get; }

        public AsyncRelayCommand ChangeRoleCommand { get; }

        public AsyncRelayCommand ToggleStatusCommand { get; }

        public AsyncRelayCommand DeleteUserCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var users = await _users.GetUsersAsync();
                var rows = users
                    .OrderBy(item => item.Name ?? string.Empty)
                    .Select((user, index) => new UserDisplayRow(
                        user,
                        index + 1,
                        AssignableRoles,
                        CanManageRole(user),
                        CanToggleStatus(user),
                        CanDeleteUser(user)))
                    .ToList();

                ViewModelCollectionHelpers.ReplaceCollection(Items, rows);
                ItemsView.Refresh();
                RecalculatePresentationState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ResetAndRefreshAsync()
        {
            ClearFilters();
            await LoadAsync();
        }

        private void ApplyFilters()
        {
            _searchText = (DraftSearchText ?? string.Empty).Trim();
            _roleFilter = ViewModelCollectionHelpers.Normalize(DraftRoleFilter);
            _statusFilter = ViewModelCollectionHelpers.Normalize(DraftStatusFilter);
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ClearFilters()
        {
            _searchText = string.Empty;
            _roleFilter = string.Empty;
            _statusFilter = string.Empty;
            DraftSearchText = string.Empty;
            DraftRoleFilter = string.Empty;
            DraftStatusFilter = string.Empty;
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private async Task CreateAccountAsync()
        {
            var request = _dialogs.ShowAddAccountDialog();
            if (request == null)
            {
                return;
            }

            var response = await _users.CreateUserAsync(request);
            if (response.Success)
            {
                _notifications.ShowSuccess("Account created", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Account creation failed", response.Message);
            }
        }

        private async Task ChangeRoleAsync(object parameter)
        {
            var row = parameter as UserDisplayRow;
            if (row == null || !row.CanApplyRoleChange)
            {
                return;
            }

            var response = await _users.UpdateUserAsync(new UpdateUserAccountRequest
            {
                Id = row.Id,
                Name = row.Name,
                Email = row.Email,
                Role = row.PendingRole
            });

            if (response.Success)
            {
                _notifications.ShowSuccess("Role updated", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Role update failed", response.Message);
            }
        }

        private async Task ToggleStatusAsync(object parameter)
        {
            var row = parameter as UserDisplayRow;
            if (row == null)
            {
                return;
            }

            var response = await _users.ToggleUserStatusAsync(row.Id, !row.IsActive);
            if (response.Success)
            {
                _notifications.ShowSuccess("Account updated", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Update failed", response.Message);
            }
        }

        private async Task DeleteUserAsync(object parameter)
        {
            var row = parameter as UserDisplayRow;
            if (row == null)
            {
                return;
            }

            if (!_dialogs.Confirm("Delete User", $"Delete account {row.Name} ({row.Email}) permanently?"))
            {
                return;
            }

            var response = await _users.DeleteUserAsync(row.Id);
            if (response.Success)
            {
                _notifications.ShowSuccess("Account deleted", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Deletion failed", response.Message);
            }
        }

        private bool FilterUser(object parameter)
        {
            var row = parameter as UserDisplayRow;
            if (row == null)
            {
                return false;
            }

            var search = SearchText.Trim().ToLowerInvariant();
            var role = ViewModelCollectionHelpers.Normalize(RoleFilter);
            var status = ViewModelCollectionHelpers.Normalize(StatusFilter);
            var blob = string.Format("{0} {1} {2}", row.Name, row.Email, row.Role).ToLowerInvariant();

            return (search.Length == 0 || blob.Contains(search))
                && (role.Length == 0 || row.RoleKey == role)
                && (status.Length == 0 || row.AccountStatusKey == status);
        }

        private string SearchText => _searchText ?? string.Empty;

        private string RoleFilter => _roleFilter ?? string.Empty;

        private string StatusFilter => _statusFilter ?? string.Empty;

        private void RecalculatePresentationState()
        {
            TotalAccountsCount = Items.Count;
            ActiveAccountsCount = Items.Count(item => item.IsActive);
            AdminAccountsCount = Items.Count(item => item.RoleKey == "admin");
            LibrarianAccountsCount = Items.Count(item => item.RoleKey == "librarian" || item.RoleKey == "librarianassistant");
            VisibleAccountsCount = Items.Count(FilterUserRow);
            HasAnyUsers = TotalAccountsCount > 0;
            HasVisibleUsers = VisibleAccountsCount > 0;

            if (!HasAnyUsers)
            {
                EmptyStateTitle = "No registered accounts";
                EmptyStateDescription = "Create staff and supplier accounts to start managing the library workspace.";
            }
            else if (!HasVisibleUsers)
            {
                EmptyStateTitle = "No matching accounts";
                EmptyStateDescription = "Try adjusting the search terms or clearing the role and account status filters.";
            }
            else
            {
                EmptyStateTitle = string.Empty;
                EmptyStateDescription = string.Empty;
            }

            StatusMessage = HasAnyUsers
                ? $"Showing {VisibleAccountsCount} of {TotalAccountsCount} accounts. Active: {ActiveAccountsCount}. Admins: {AdminAccountsCount}."
                : "Create and manage accounts through the connected WCF user service.";
        }

        private bool FilterUserRow(UserDisplayRow row)
        {
            return FilterUser(row);
        }

        private bool CanManageRole(User user)
        {
            if (user == null)
            {
                return false;
            }

            var role = ViewModelCollectionHelpers.Normalize(user.Role);
            return role != "admin" && role != "user";
        }

        private static bool CanToggleStatus(User user)
        {
            return user != null && ViewModelCollectionHelpers.Normalize(user.Role) != "admin";
        }

        private bool CanDeleteUser(User user)
        {
            return user != null
                && ViewModelCollectionHelpers.Normalize(user.Role) != "admin"
                && !string.Equals(user.Id, _session.CurrentUser?.Id, StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class OrdersViewModel : BaseViewModel
    {
        private readonly IAppSession _session;
        private readonly IOrderDataService _orders;
        private readonly IUserDirectoryService _users;
        private readonly IDialogService _dialogs;
        private readonly INotificationService _notifications;
        private string _searchText;
        private string _statusFilter;
        private string _draftSearchText;
        private string _draftStatusFilter;
        private int _totalOrdersCount;
        private int _pendingOrdersCount;
        private int _deliveredOrdersCount;
        private int _visibleOrdersCount;
        private bool _hasAnyOrders;
        private bool _hasVisibleOrders;
        private string _emptyStateTitle;
        private string _emptyStateDescription;

        public OrdersViewModel(
            IAppSession session,
            IOrderDataService orders,
            IUserDirectoryService users,
            IDialogService dialogs,
            INotificationService notifications)
        {
            _session = session;
            _orders = orders;
            _users = users;
            _dialogs = dialogs;
            _notifications = notifications;

            DisplayName = IsAdmin ? "Orders" : "Assigned Orders";
            Subtitle = IsAdmin
                ? "Create and confirm supplier orders."
                : "Update availability, pricing, and delivery status for assigned orders.";

            Items = new ObservableCollection<OrderDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterOrder;

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ResetAndRefreshCommand = new AsyncRelayCommand(ResetAndRefreshAsync);
            ApplyFiltersCommand = new RelayCommand(ApplyFilters);
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            CreateOrderCommand = new AsyncRelayCommand(CreateOrderAsync, () => IsAdmin);
            OpenWorkflowCommand = new AsyncRelayCommand(OpenWorkflowAsync, parameter => parameter is OrderDisplayRow);

            EmptyStateTitle = IsAdmin
                ? "No procurement orders yet"
                : "No assigned orders yet";
            EmptyStateDescription = IsAdmin
                ? "Create a supplier order to start the procurement workflow."
                : "Orders assigned to your supplier account will appear here once they are created.";
        }

        public ObservableCollection<OrderDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public bool IsAdmin => ViewModelCollectionHelpers.Normalize(_session.Role) == "admin";

        public bool IsSupplier => ViewModelCollectionHelpers.Normalize(_session.Role) == "supplier";

        public string DraftSearchText
        {
            get => _draftSearchText;
            set
            {
                SetProperty(ref _draftSearchText, value);
            }
        }

        public string DraftStatusFilter
        {
            get => _draftStatusFilter;
            set
            {
                SetProperty(ref _draftStatusFilter, value);
            }
        }

        public int TotalOrdersCount
        {
            get => _totalOrdersCount;
            private set => SetProperty(ref _totalOrdersCount, value);
        }

        public int PendingOrdersCount
        {
            get => _pendingOrdersCount;
            private set => SetProperty(ref _pendingOrdersCount, value);
        }

        public int DeliveredOrdersCount
        {
            get => _deliveredOrdersCount;
            private set => SetProperty(ref _deliveredOrdersCount, value);
        }

        public int VisibleOrdersCount
        {
            get => _visibleOrdersCount;
            private set => SetProperty(ref _visibleOrdersCount, value);
        }

        public bool HasAnyOrders
        {
            get => _hasAnyOrders;
            private set => SetProperty(ref _hasAnyOrders, value);
        }

        public bool HasVisibleOrders
        {
            get => _hasVisibleOrders;
            private set => SetProperty(ref _hasVisibleOrders, value);
        }

        public string EmptyStateTitle
        {
            get => _emptyStateTitle;
            private set => SetProperty(ref _emptyStateTitle, value);
        }

        public string EmptyStateDescription
        {
            get => _emptyStateDescription;
            private set => SetProperty(ref _emptyStateDescription, value);
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand ResetAndRefreshCommand { get; }

        public RelayCommand ApplyFiltersCommand { get; }

        public RelayCommand ClearFiltersCommand { get; }

        public AsyncRelayCommand CreateOrderCommand { get; }

        public AsyncRelayCommand OpenWorkflowCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var orders = await _orders.GetOrdersAsync(IsAdmin);
                var items = orders
                    .OrderByDescending(item => item.UpdatedAt)
                    .Select((order, index) => new OrderDisplayRow(order, index + 1))
                    .ToList();

                ViewModelCollectionHelpers.ReplaceCollection(Items, items);
                ItemsView.Refresh();
                RecalculatePresentationState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ResetAndRefreshAsync()
        {
            ClearFilters();
            await LoadAsync();
        }

        private void ApplyFilters()
        {
            _searchText = (DraftSearchText ?? string.Empty).Trim();
            _statusFilter = ViewModelCollectionHelpers.Normalize(DraftStatusFilter);
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ClearFilters()
        {
            _searchText = string.Empty;
            _statusFilter = string.Empty;
            DraftSearchText = string.Empty;
            DraftStatusFilter = string.Empty;
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private async Task CreateOrderAsync()
        {
            var suppliers = (await _users.GetUsersAsync())
                .Where(user =>
                    ViewModelCollectionHelpers.Normalize(user.Role) == "supplier" &&
                    user.IsActive &&
                    user.AccountVerified)
                .OrderBy(user => user.Name)
                .ToList();

            if (suppliers.Count == 0)
            {
                _notifications.ShowWarning("No suppliers", "Create or activate a supplier account before creating an order.");
                return;
            }

            var request = _dialogs.ShowCreateOrderDialog(suppliers);
            if (request == null)
            {
                return;
            }

            var response = await _orders.CreateOrderAsync(request);
            if (response.Success)
            {
                _notifications.ShowSuccess("Order created", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Order creation failed", response.Message);
            }
        }

        private async Task OpenWorkflowAsync(object parameter)
        {
            var row = parameter as OrderDisplayRow;
            if (row == null || row.Order == null)
            {
                return;
            }

            var status = ViewModelCollectionHelpers.Normalize(row.Status);
            var wasChanged = _dialogs.ShowOrderWorkflowDialog(
                row.Order,
                IsSupplier && status == "pending",
                IsSupplier && status == "processed",
                IsAdmin && status == "delivered",
                _orders,
                _notifications);

            if (wasChanged)
            {
                await LoadAsync();
            }
        }

        private bool FilterOrder(object parameter)
        {
            var order = parameter as OrderDisplayRow;
            if (order == null)
            {
                return false;
            }

            var search = (SearchText ?? string.Empty).Trim().ToLowerInvariant();
            var status = ViewModelCollectionHelpers.Normalize(StatusFilter);
            var blob = $"{order.OrderId} {order.SupplierName} {order.SupplierEmail} {order.Status}".ToLowerInvariant();

            return (search.Length == 0 || blob.Contains(search))
                && (status.Length == 0 || ViewModelCollectionHelpers.Normalize(order.Status) == status);
        }

        private string SearchText => _searchText ?? string.Empty;

        private string StatusFilter => _statusFilter ?? string.Empty;

        private void RecalculatePresentationState()
        {
            TotalOrdersCount = Items.Count;
            PendingOrdersCount = Items.Count(item => item.StatusKey == "pending");
            DeliveredOrdersCount = Items.Count(item => item.StatusKey == "delivered");
            VisibleOrdersCount = Items.Count(FilterOrderRow);
            HasAnyOrders = TotalOrdersCount > 0;
            HasVisibleOrders = VisibleOrdersCount > 0;

            if (!HasAnyOrders)
            {
                EmptyStateTitle = IsAdmin
                    ? "No procurement orders yet"
                    : "No assigned orders yet";
                EmptyStateDescription = IsAdmin
                    ? "Create a supplier order to start the procurement workflow."
                    : "Orders assigned to your supplier account will appear here once they are created.";
            }
            else if (!HasVisibleOrders)
            {
                EmptyStateTitle = "No matching orders";
                EmptyStateDescription = "Try adjusting the search terms or clearing the status filter.";
            }
            else
            {
                EmptyStateTitle = string.Empty;
                EmptyStateDescription = string.Empty;
            }

            StatusMessage = HasAnyOrders
                ? $"Showing {VisibleOrdersCount} of {TotalOrdersCount} orders. Pending: {PendingOrdersCount}. Delivered: {DeliveredOrdersCount}."
                : IsAdmin
                    ? "Create and confirm supplier orders through the connected WCF service."
                    : "Assigned supplier orders will appear here and stay synced with the WCF order service.";
        }

        private bool FilterOrderRow(OrderDisplayRow row)
        {
            return FilterOrder(row);
        }
    }

    public sealed class BorrowManagementViewModel : BaseViewModel
    {
        private readonly IAppSession _session;
        private readonly IBorrowDataService _borrows;
        private readonly IDialogService _dialogs;
        private readonly bool _onlyMine;
        private string _searchText;
        private string _statusFilter;
        private string _selectedTab;

        public BorrowManagementViewModel(IAppSession session, IBorrowDataService borrows, IDialogService dialogs, bool onlyMine)
        {
            _session = session;
            _borrows = borrows;
            _dialogs = dialogs;
            _onlyMine = onlyMine;
            _selectedTab = onlyMine ? "active" : "all";

            DisplayName = onlyMine ? "My Borrowed Books" : "Circulation";
            Subtitle = onlyMine
                ? "Track not returned, overdue, and returned books."
                : "Borrowing activity with book, member, due-date, and status visibility.";

            Items = new ObservableCollection<BorrowDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterBorrow;

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ShowActiveCommand = new RelayCommand(() => SelectTab("active"), () => _onlyMine);
            ShowOverdueCommand = new RelayCommand(() => SelectTab("overdue"), () => _onlyMine);
            ShowReturnedCommand = new RelayCommand(() => SelectTab("returned"), () => _onlyMine);
            ViewDetailsCommand = new RelayCommand(parameter => ShowBorrowDetails(parameter as BorrowDisplayRow), parameter => parameter is BorrowDisplayRow);
        }

        public ObservableCollection<BorrowDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public bool IsOnlyMine => _onlyMine;

        public bool IsActiveTab => _selectedTab == "active";

        public bool IsOverdueTab => _selectedTab == "overdue";

        public bool IsReturnedTab => _selectedTab == "returned";

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ItemsView.Refresh();
                }
            }
        }

        public string StatusFilter
        {
            get => _statusFilter;
            set
            {
                if (SetProperty(ref _statusFilter, value))
                {
                    ItemsView.Refresh();
                }
            }
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public RelayCommand ShowActiveCommand { get; }

        public RelayCommand ShowOverdueCommand { get; }

        public RelayCommand ShowReturnedCommand { get; }

        public RelayCommand ViewDetailsCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var borrows = await _borrows.GetBorrowsAsync(_onlyMine);
                var rows = borrows
                    .Select(item => new BorrowDisplayRow(item))
                    .OrderByDescending(item => item.BorrowDate)
                    .ToList();

                ViewModelCollectionHelpers.ReplaceCollection(Items, rows);
                StatusMessage = $"Loaded {Items.Count} borrow records.";
                ItemsView.Refresh();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool FilterBorrow(object parameter)
        {
            var borrow = parameter as BorrowDisplayRow;
            if (borrow == null)
            {
                return false;
            }

            var search = (SearchText ?? string.Empty).Trim().ToLowerInvariant();
            var status = ViewModelCollectionHelpers.Normalize(StatusFilter);
            var blob = $"{borrow.UserName} {borrow.Title} {borrow.Author} {borrow.DisplayStatus}".ToLowerInvariant();

            var matchesSearch = search.Length == 0 || blob.Contains(search);
            var matchesStatus = status.Length == 0 || ViewModelCollectionHelpers.Normalize(borrow.DisplayStatus) == status;
            var matchesTab = !_onlyMine || _selectedTab == "all" || ViewModelCollectionHelpers.Normalize(borrow.DisplayStatus) == _selectedTab;
            return matchesSearch && matchesStatus && matchesTab;
        }

        private void SelectTab(string tab)
        {
            if (SetProperty(ref _selectedTab, tab))
            {
                OnPropertyChanged(nameof(IsActiveTab));
                OnPropertyChanged(nameof(IsOverdueTab));
                OnPropertyChanged(nameof(IsReturnedTab));
                ItemsView.Refresh();
            }
        }

        private void ShowBorrowDetails(BorrowDisplayRow row)
        {
            if (row == null)
            {
                return;
            }

            _dialogs.ShowBookDetails(new Book
            {
                Id = row.BookId,
                Title = row.Title,
                Author = row.Author,
                Isbn = row.Isbn,
                Price = row.Price,
                DisplayStatus = row.DisplayStatus
            });
        }
    }

    public sealed class ReservationManagementViewModel : BaseViewModel
    {
        private readonly IAppSession _session;
        private readonly IReservationDataService _reservations;
        private readonly IDialogService _dialogs;
        private readonly INotificationService _notifications;
        private readonly bool _onlyMine;
        private string _searchText;
        private string _statusFilter;
        private string _draftSearchText;
        private string _draftStatusFilter;
        private int _totalReservationsCount;
        private int _pendingReservationsCount;
        private int _reservedReservationsCount;
        private int _fulfilledReservationsCount;
        private int _activeReservationsCount;
        private int _visibleReservationsCount;
        private bool _hasAnyReservations;
        private bool _hasVisibleReservations;
        private string _emptyStateTitle;
        private string _emptyStateDescription;

        public ReservationManagementViewModel(
            IAppSession session,
            IReservationDataService reservations,
            IDialogService dialogs,
            INotificationService notifications,
            bool onlyMine)
        {
            _session = session;
            _reservations = reservations;
            _dialogs = dialogs;
            _notifications = notifications;
            _onlyMine = onlyMine;

            DisplayName = onlyMine ? "My Reservations" : "Reservation Management";
            Subtitle = onlyMine
                ? "Monitor your reservation pipeline and pickup readiness."
                : "Process queued reservations and update lifecycle statuses.";

            Items = new ObservableCollection<ReservationDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterReservation;

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ResetAndRefreshCommand = new AsyncRelayCommand(ResetAndRefreshAsync);
            ApplyFiltersCommand = new RelayCommand(ApplyFilters);
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            UpdateStatusCommand = new AsyncRelayCommand(UpdateStatusAsync, parameter => parameter is ReservationDisplayRow row && row.CanManageStatus && !row.IsTerminal);

            EmptyStateTitle = onlyMine ? "No reservations found" : "No reservations found";
            EmptyStateDescription = onlyMine
                ? "Reserve an unavailable title from the books workspace to start tracking it here."
                : "Reservation requests from members will appear here once they are created.";
        }

        public ObservableCollection<ReservationDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public bool IsOnlyMine => _onlyMine;

        public bool IsStaffWorkspace => !_onlyMine;

        public string SearchPrompt => IsOnlyMine ? "Search Title / Author / ISBN" : "Search User / Book";

        public string FilterDescription => IsOnlyMine
            ? "Search by title, author, or ISBN and narrow the results by reservation status."
            : "Search member, email, or book details and apply the same reservation status filters used in the MERN client.";

        public string DraftSearchText
        {
            get => _draftSearchText;
            set => SetProperty(ref _draftSearchText, value);
        }

        public string DraftStatusFilter
        {
            get => _draftStatusFilter;
            set => SetProperty(ref _draftStatusFilter, value);
        }

        public int TotalReservationsCount
        {
            get => _totalReservationsCount;
            private set => SetProperty(ref _totalReservationsCount, value);
        }

        public int PendingReservationsCount
        {
            get => _pendingReservationsCount;
            private set => SetProperty(ref _pendingReservationsCount, value);
        }

        public int ReservedReservationsCount
        {
            get => _reservedReservationsCount;
            private set => SetProperty(ref _reservedReservationsCount, value);
        }

        public int FulfilledReservationsCount
        {
            get => _fulfilledReservationsCount;
            private set => SetProperty(ref _fulfilledReservationsCount, value);
        }

        public int ActiveReservationsCount
        {
            get => _activeReservationsCount;
            private set => SetProperty(ref _activeReservationsCount, value);
        }

        public int VisibleReservationsCount
        {
            get => _visibleReservationsCount;
            private set => SetProperty(ref _visibleReservationsCount, value);
        }

        public bool HasAnyReservations
        {
            get => _hasAnyReservations;
            private set => SetProperty(ref _hasAnyReservations, value);
        }

        public bool HasVisibleReservations
        {
            get => _hasVisibleReservations;
            private set => SetProperty(ref _hasVisibleReservations, value);
        }

        public string EmptyStateTitle
        {
            get => _emptyStateTitle;
            private set => SetProperty(ref _emptyStateTitle, value);
        }

        public string EmptyStateDescription
        {
            get => _emptyStateDescription;
            private set => SetProperty(ref _emptyStateDescription, value);
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand ResetAndRefreshCommand { get; }

        public RelayCommand ApplyFiltersCommand { get; }

        public RelayCommand ClearFiltersCommand { get; }

        public AsyncRelayCommand UpdateStatusCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var reservations = await _reservations.GetReservationsAsync(_onlyMine);
                var rows = reservations
                    .OrderByDescending(item => item.RequestedAt)
                    .Select((reservation, index) => new ReservationDisplayRow(reservation, index + 1, !_onlyMine))
                    .ToList();

                ViewModelCollectionHelpers.ReplaceCollection(Items, rows);
                ItemsView.Refresh();
                RecalculatePresentationState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ResetAndRefreshAsync()
        {
            ClearFilters();
            await LoadAsync();
        }

        private void ApplyFilters()
        {
            _searchText = (DraftSearchText ?? string.Empty).Trim();
            _statusFilter = ViewModelCollectionHelpers.Normalize(DraftStatusFilter);
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ClearFilters()
        {
            _searchText = string.Empty;
            _statusFilter = string.Empty;
            DraftSearchText = string.Empty;
            DraftStatusFilter = string.Empty;
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private async Task UpdateStatusAsync(object parameter)
        {
            var row = parameter as ReservationDisplayRow;
            if (row == null || !row.CanManageStatus)
            {
                return;
            }

            if (!row.CanApplyUpdate)
            {
                _notifications.ShowInfo("No update queued", "Select Fulfilled or Cancelled before applying the reservation update.");
                return;
            }

            var response = await _reservations.UpdateStatusAsync(
                row.Id,
                row.PendingStatus,
                string.Equals(row.PendingStatus, "CANCELLED", StringComparison.OrdinalIgnoreCase)
                    ? "Cancelled by library staff."
                    : null);

            if (response.Success)
            {
                _notifications.ShowSuccess("Reservation updated", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Update failed", response.Message);
            }
        }

        private bool FilterReservation(object parameter)
        {
            var row = parameter as ReservationDisplayRow;
            if (row == null)
            {
                return false;
            }

            var search = SearchText.Trim().ToLowerInvariant();
            var status = StatusFilter;

            return (search.Length == 0 || row.SearchBlob.Contains(search))
                && (status.Length == 0 || row.StatusKey == status);
        }

        private string SearchText => _searchText ?? string.Empty;

        private string StatusFilter => _statusFilter ?? string.Empty;

        private void RecalculatePresentationState()
        {
            TotalReservationsCount = Items.Count;
            PendingReservationsCount = Items.Count(item => item.StatusKey == "pending");
            ReservedReservationsCount = Items.Count(item => item.StatusKey == "reserved");
            FulfilledReservationsCount = Items.Count(item => item.StatusKey == "fulfilled");
            ActiveReservationsCount = Items.Count(item => !item.IsTerminal);
            VisibleReservationsCount = Items.Count(FilterReservationRow);
            HasAnyReservations = TotalReservationsCount > 0;
            HasVisibleReservations = VisibleReservationsCount > 0;

            if (!HasAnyReservations)
            {
                EmptyStateTitle = IsOnlyMine ? "No reservations found" : "No reservation requests found";
                EmptyStateDescription = IsOnlyMine
                    ? "Reserve an unavailable title from the books workspace to start tracking it here."
                    : "Reservation requests from members will appear here once they are created.";
            }
            else if (!HasVisibleReservations)
            {
                EmptyStateTitle = "No matching reservations";
                EmptyStateDescription = "Try broadening the search terms or clearing the status filter.";
            }
            else
            {
                EmptyStateTitle = string.Empty;
                EmptyStateDescription = string.Empty;
            }

            StatusMessage = HasAnyReservations
                ? IsOnlyMine
                    ? string.Format(
                        "Showing {0} of {1} reservations. Active: {2}. Fulfilled: {3}.",
                        VisibleReservationsCount,
                        TotalReservationsCount,
                        ActiveReservationsCount,
                        FulfilledReservationsCount)
                    : string.Format(
                        "Showing {0} of {1} reservations. Pending: {2}. Reserved: {3}. Fulfilled: {4}.",
                        VisibleReservationsCount,
                        TotalReservationsCount,
                        PendingReservationsCount,
                        ReservedReservationsCount,
                        FulfilledReservationsCount)
                : IsOnlyMine
                    ? "Your reservation history will appear here once you place a reservation."
                    : "Reservation requests from members will appear here once they are created.";
        }

        private bool FilterReservationRow(ReservationDisplayRow row)
        {
            return FilterReservation(row);
        }
    }

    public sealed class FineManagementViewModel : BaseViewModel
    {
        private readonly IAppSession _session;
        private readonly IFineDataService _fines;
        private readonly IDialogService _dialogs;
        private readonly INotificationService _notifications;
        private readonly bool _onlyMine;
        private readonly List<FineRecordDisplayRow> _outstandingRows;
        private readonly List<FineRecordDisplayRow> _historyRows;
        private readonly List<FineRecordDisplayRow> _mineRows;
        private string _searchText;
        private string _fineTypeFilter;
        private string _paidFilter;
        private string _paymentMethodFilter;
        private string _draftSearchText;
        private string _draftFineTypeFilter;
        private string _draftPaidFilter;
        private string _draftPaymentMethodFilter;
        private string _selectedTab;
        private int _visibleRecordsCount;
        private bool _hasAnyRecords;
        private bool _hasVisibleRecords;
        private int _outstandingRowsCount;
        private double _outstandingAmount;
        private int _paidRowsCount;
        private double _collectedAmount;
        private int _totalRecordsCount;
        private int _paidRecordsCount;
        private int _unpaidRecordsCount;
        private double _unpaidAmount;
        private string _emptyStateTitle;
        private string _emptyStateDescription;

        public FineManagementViewModel(
            IAppSession session,
            IFineDataService fines,
            IDialogService dialogs,
            INotificationService notifications,
            bool onlyMine)
        {
            _session = session;
            _fines = fines;
            _dialogs = dialogs;
            _notifications = notifications;
            _onlyMine = onlyMine;
            _outstandingRows = new List<FineRecordDisplayRow>();
            _historyRows = new List<FineRecordDisplayRow>();
            _mineRows = new List<FineRecordDisplayRow>();
            _selectedTab = onlyMine ? "records" : "outstanding";

            DisplayName = onlyMine ? "My Fine Records" : "Fine Collection";
            Subtitle = onlyMine
                ? "View paid and outstanding fines generated by library returns."
                : "Track outstanding fines and paid collection history.";

            Items = new ObservableCollection<FineRecordDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterFine;

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ResetAndRefreshCommand = new AsyncRelayCommand(ResetAndRefreshAsync);
            ApplyFiltersCommand = new RelayCommand(ApplyFilters);
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            ShowOutstandingCommand = new AsyncRelayCommand(() => SelectTabAsync("outstanding"), () => !_onlyMine);
            ShowHistoryCommand = new AsyncRelayCommand(() => SelectTabAsync("history"), () => !_onlyMine);
            ViewDetailsCommand = new RelayCommand(parameter => ShowFineDetails(parameter as FineRecordDisplayRow), parameter => parameter is FineRecordDisplayRow);
            CollectFineCommand = new AsyncRelayCommand(CollectFineAsync, parameter => CanCollect(parameter as FineRecordDisplayRow));

            EmptyStateTitle = onlyMine ? "No fine records found" : "No fine records found";
            EmptyStateDescription = onlyMine
                ? "Fines generated by overdue, damaged, or lost returns will appear here."
                : "Outstanding fines and collection history will appear here once return workflows generate them.";
        }

        public ObservableCollection<FineRecordDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public bool IsOnlyMine => _onlyMine;

        public bool ShowTabs => !_onlyMine;

        public bool ShowMyGrid => _onlyMine;

        public bool ShowOutstandingGrid => !_onlyMine && IsOutstandingTab;

        public bool ShowHistoryGrid => !_onlyMine && IsHistoryTab;

        public bool IsOutstandingTab => _selectedTab == "outstanding";

        public bool IsHistoryTab => _selectedTab == "history";

        public bool ShowFineTypeFilter => IsOnlyMine || IsOutstandingTab;

        public bool ShowPaidFilter => IsOnlyMine;

        public bool ShowPaymentMethodFilter => !_onlyMine && IsHistoryTab;

        public string FilterDescription
        {
            get
            {
                if (IsOnlyMine)
                {
                    return "Search by book title and filter by fine type or payment status.";
                }

                return IsHistoryTab
                    ? "Search paid records by user or book and filter by payment method."
                    : "Search unpaid records by user, email, book, or borrow id and filter by fine type.";
            }
        }

        public string SearchPrompt
        {
            get
            {
                if (IsOnlyMine)
                {
                    return "Search Book Title";
                }

                return IsHistoryTab ? "Search User / Book" : "Search User / Book / Borrow ID";
            }
        }

        public string DraftSearchText
        {
            get => _draftSearchText;
            set => SetProperty(ref _draftSearchText, value);
        }

        public string DraftFineTypeFilter
        {
            get => _draftFineTypeFilter;
            set => SetProperty(ref _draftFineTypeFilter, value);
        }

        public string DraftPaidFilter
        {
            get => _draftPaidFilter;
            set => SetProperty(ref _draftPaidFilter, value);
        }

        public string DraftPaymentMethodFilter
        {
            get => _draftPaymentMethodFilter;
            set => SetProperty(ref _draftPaymentMethodFilter, value);
        }

        public int VisibleRecordsCount
        {
            get => _visibleRecordsCount;
            private set => SetProperty(ref _visibleRecordsCount, value);
        }

        public bool HasAnyRecords
        {
            get => _hasAnyRecords;
            private set => SetProperty(ref _hasAnyRecords, value);
        }

        public bool HasVisibleRecords
        {
            get => _hasVisibleRecords;
            private set => SetProperty(ref _hasVisibleRecords, value);
        }

        public int OutstandingRowsCount
        {
            get => _outstandingRowsCount;
            private set => SetProperty(ref _outstandingRowsCount, value);
        }

        public double OutstandingAmount
        {
            get => _outstandingAmount;
            private set => SetProperty(ref _outstandingAmount, value);
        }

        public int PaidRowsCount
        {
            get => _paidRowsCount;
            private set => SetProperty(ref _paidRowsCount, value);
        }

        public double CollectedAmount
        {
            get => _collectedAmount;
            private set => SetProperty(ref _collectedAmount, value);
        }

        public int TotalRecordsCount
        {
            get => _totalRecordsCount;
            private set => SetProperty(ref _totalRecordsCount, value);
        }

        public int PaidRecordsCount
        {
            get => _paidRecordsCount;
            private set => SetProperty(ref _paidRecordsCount, value);
        }

        public int UnpaidRecordsCount
        {
            get => _unpaidRecordsCount;
            private set => SetProperty(ref _unpaidRecordsCount, value);
        }

        public double UnpaidAmount
        {
            get => _unpaidAmount;
            private set => SetProperty(ref _unpaidAmount, value);
        }

        public string EmptyStateTitle
        {
            get => _emptyStateTitle;
            private set => SetProperty(ref _emptyStateTitle, value);
        }

        public string EmptyStateDescription
        {
            get => _emptyStateDescription;
            private set => SetProperty(ref _emptyStateDescription, value);
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand ResetAndRefreshCommand { get; }

        public RelayCommand ApplyFiltersCommand { get; }

        public RelayCommand ClearFiltersCommand { get; }

        public AsyncRelayCommand ShowOutstandingCommand { get; }

        public AsyncRelayCommand ShowHistoryCommand { get; }

        public RelayCommand ViewDetailsCommand { get; }

        public AsyncRelayCommand CollectFineCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                if (_onlyMine)
                {
                    _mineRows.Clear();

                    var items = (await _fines.GetFinesAsync(true))
                        .OrderByDescending(item => item.CreatedAt)
                        .ToList();

                    _mineRows.AddRange(BuildFineRows(items, new Dictionary<string, Tuple<int, double>>(StringComparer.OrdinalIgnoreCase)));
                }
                else
                {
                    _outstandingRows.Clear();
                    _historyRows.Clear();

                    var outstandingItems = (await _fines.GetFinesAsync(false))
                        .Where(item => !item.IsPaid)
                        .OrderByDescending(item => item.CreatedAt)
                        .ToList();

                    var historyItems = (await _fines.GetFineHistoryAsync())
                        .Where(item => item.IsPaid || item.PaidAt != null)
                        .OrderByDescending(item => item.PaidAt ?? item.UpdatedAt)
                        .ToList();

                    var aggregates = outstandingItems
                        .Where(item => !string.IsNullOrWhiteSpace(item.BorrowId))
                        .GroupBy(item => item.BorrowId, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(
                            group => group.Key,
                            group => Tuple.Create(group.Count(), group.Sum(entry => entry.FineAmount)),
                            StringComparer.OrdinalIgnoreCase);

                    _outstandingRows.AddRange(BuildFineRows(outstandingItems, aggregates));
                    _historyRows.AddRange(BuildFineRows(historyItems, aggregates));
                }

                ApplyActiveDataset();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ResetAndRefreshAsync()
        {
            ClearFilters();
            await LoadAsync();
        }

        private async Task SelectTabAsync(string tab)
        {
            if (_selectedTab == tab)
            {
                return;
            }

            _selectedTab = tab;
            OnPropertyChanged(nameof(IsOutstandingTab));
            OnPropertyChanged(nameof(IsHistoryTab));
            OnPropertyChanged(nameof(ShowFineTypeFilter));
            OnPropertyChanged(nameof(ShowPaidFilter));
            OnPropertyChanged(nameof(ShowPaymentMethodFilter));
            OnPropertyChanged(nameof(FilterDescription));
            OnPropertyChanged(nameof(SearchPrompt));
            OnPropertyChanged(nameof(ShowOutstandingGrid));
            OnPropertyChanged(nameof(ShowHistoryGrid));
            CollectFineCommand.RaiseCanExecuteChanged();
            ApplyActiveDataset();
            await Task.CompletedTask;
        }

        private void ApplyFilters()
        {
            _searchText = (DraftSearchText ?? string.Empty).Trim();
            _fineTypeFilter = ViewModelCollectionHelpers.Normalize(DraftFineTypeFilter);
            _paidFilter = ViewModelCollectionHelpers.Normalize(DraftPaidFilter);
            _paymentMethodFilter = ViewModelCollectionHelpers.Normalize(DraftPaymentMethodFilter);
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ClearFilters()
        {
            _searchText = string.Empty;
            _fineTypeFilter = string.Empty;
            _paidFilter = string.Empty;
            _paymentMethodFilter = string.Empty;
            DraftSearchText = string.Empty;
            DraftFineTypeFilter = string.Empty;
            DraftPaidFilter = string.Empty;
            DraftPaymentMethodFilter = string.Empty;
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ApplyActiveDataset()
        {
            IEnumerable<FineRecordDisplayRow> source;
            if (_onlyMine)
            {
                source = _mineRows;
            }
            else
            {
                source = IsHistoryTab ? _historyRows : _outstandingRows;
            }

            ViewModelCollectionHelpers.ReplaceCollection(Items, source);
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ShowFineDetails(FineRecordDisplayRow row)
        {
            if (row == null || row.Record == null)
            {
                return;
            }

            _dialogs.ShowFineDetails(row.Record);
        }

        private async Task CollectFineAsync(object parameter)
        {
            var row = parameter as FineRecordDisplayRow;
            if (row == null || string.IsNullOrWhiteSpace(row.BorrowId))
            {
                return;
            }

            if (!_dialogs.Confirm(
                "Collect Fine",
                string.Format(
                    "Collect all unpaid fine rows for borrow record {0}? Rows: {1}. Total amount: {2:0.00}.",
                    row.BorrowId,
                    row.RelatedUnpaidRows,
                    row.RelatedUnpaidAmount)))
            {
                return;
            }

            var response = await _fines.CollectFineAsync(row.BorrowId);
            if (response.Success)
            {
                _notifications.ShowSuccess(
                    "Fine collected",
                    string.Format("{0} Paid rows: {1}. Total: {2:0.00}", response.Message, response.PaidRows, response.TotalAmount));
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Collection failed", response.Message);
            }
        }

        private bool FilterFine(object parameter)
        {
            var row = parameter as FineRecordDisplayRow;
            if (row == null)
            {
                return false;
            }

            var search = SearchText.Trim().ToLowerInvariant();
            var fineType = FineTypeFilter;
            var paid = PaidFilter;
            var paymentMethod = PaymentMethodFilter;
            var matchesSearch = search.Length == 0 || row.SearchBlob.Contains(search);

            if (_onlyMine)
            {
                return matchesSearch
                    && (fineType.Length == 0 || row.FineTypeKey == fineType)
                    && (paid.Length == 0 || row.PaymentStatusKey == paid);
            }

            if (IsHistoryTab)
            {
                return matchesSearch
                    && (paymentMethod.Length == 0 || row.PaymentMethodKey == paymentMethod);
            }

            return matchesSearch
                && (fineType.Length == 0 || row.FineTypeKey == fineType);
        }

        private string SearchText => _searchText ?? string.Empty;

        private string FineTypeFilter => _fineTypeFilter ?? string.Empty;

        private string PaidFilter => _paidFilter ?? string.Empty;

        private string PaymentMethodFilter => _paymentMethodFilter ?? string.Empty;

        private bool CanCollect(FineRecordDisplayRow row)
        {
            return !_onlyMine
                && !IsHistoryTab
                && row != null
                && !row.IsPaid
                && !string.IsNullOrWhiteSpace(row.BorrowId);
        }

        private void RecalculatePresentationState()
        {
            OutstandingRowsCount = _outstandingRows.Count;
            OutstandingAmount = _outstandingRows.Sum(item => item.FineAmount);
            PaidRowsCount = _historyRows.Count;
            CollectedAmount = _historyRows.Sum(item => item.FineAmount);

            TotalRecordsCount = _mineRows.Count;
            PaidRecordsCount = _mineRows.Count(item => item.IsPaid);
            UnpaidRecordsCount = _mineRows.Count(item => !item.IsPaid);
            UnpaidAmount = _mineRows.Where(item => !item.IsPaid).Sum(item => item.FineAmount);

            VisibleRecordsCount = Items.Count(FilterFineRow);
            HasAnyRecords = Items.Count > 0;
            HasVisibleRecords = VisibleRecordsCount > 0;

            if (!HasAnyRecords)
            {
                EmptyStateTitle = IsOnlyMine ? "No fine records found" : IsHistoryTab ? "No paid records found" : "No outstanding fines found";
                EmptyStateDescription = IsOnlyMine
                    ? "Fines generated by overdue, damaged, or lost returns will appear here."
                    : IsHistoryTab
                        ? "Collected fine payments will appear here once staff record them."
                        : "Outstanding fines will appear here when return workflows create them.";
            }
            else if (!HasVisibleRecords)
            {
                EmptyStateTitle = "No matching fine records";
                EmptyStateDescription = "Try broadening the search terms or clearing the active fine filters.";
            }
            else
            {
                EmptyStateTitle = string.Empty;
                EmptyStateDescription = string.Empty;
            }

            StatusMessage = HasAnyRecords
                ? IsOnlyMine
                    ? string.Format(
                        "Showing {0} of {1} fine records. Paid: {2}. Unpaid: {3}.",
                        VisibleRecordsCount,
                        TotalRecordsCount,
                        PaidRecordsCount,
                        UnpaidRecordsCount)
                    : IsHistoryTab
                        ? string.Format(
                            "Showing {0} of {1} paid fine records. Collected amount: {2:0.00}.",
                            VisibleRecordsCount,
                            PaidRowsCount,
                            CollectedAmount)
                        : string.Format(
                            "Showing {0} of {1} outstanding fine rows. Outstanding amount: {2:0.00}.",
                            VisibleRecordsCount,
                            OutstandingRowsCount,
                            OutstandingAmount)
                : IsOnlyMine
                    ? "Fines generated by your return activity will appear here."
                    : "Outstanding fines and paid collection history will appear here once return workflows generate them.";
        }

        private bool FilterFineRow(FineRecordDisplayRow row)
        {
            return FilterFine(row);
        }

        private static List<FineRecordDisplayRow> BuildFineRows(IEnumerable<FineRecordDto> records, IDictionary<string, Tuple<int, double>> aggregates)
        {
            return (records ?? Enumerable.Empty<FineRecordDto>())
                .Select((record, index) =>
                {
                    var borrowId = record != null ? record.BorrowId ?? string.Empty : string.Empty;
                    Tuple<int, double> aggregate;
                    if (!aggregates.TryGetValue(borrowId, out aggregate))
                    {
                        aggregate = Tuple.Create(0, 0d);
                    }

                    return new FineRecordDisplayRow(record, index + 1, aggregate.Item1, aggregate.Item2);
                })
                .ToList();
        }
    }

    public sealed class ActivityLogsViewModel : BaseViewModel
    {
        private readonly IActivityLogDataService _logs;
        private readonly IDialogService _dialogs;
        private string _draftSearchText;
        private string _draftModuleFilter;
        private string _draftStatusFilter;
        private string _searchText;
        private string _moduleFilter;
        private string _statusFilter;
        private int _totalLogsCount;
        private int _visibleLogsCount;
        private int _failedLogsCount;
        private int _warningLogsCount;
        private bool _hasAnyLogs;
        private bool _hasVisibleLogs;
        private string _emptyStateTitle;
        private string _emptyStateDescription;

        public ActivityLogsViewModel(IActivityLogDataService logs, IDialogService dialogs)
        {
            _logs = logs;
            _dialogs = dialogs;
            DisplayName = "Activity Logs";
            Subtitle = "Audit system actions by module, actor, and status.";
            Items = new ObservableCollection<ActivityLogDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterLog;
            ItemsView.SortDescriptions.Add(new SortDescription(nameof(ActivityLogDisplayRow.CreatedAt), ListSortDirection.Descending));

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ResetAndRefreshCommand = new AsyncRelayCommand(ResetAndRefreshAsync);
            ApplyFiltersCommand = new RelayCommand(ApplyFilters);
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            ViewDetailsCommand = new RelayCommand(parameter => ShowDetails(parameter as ActivityLogDisplayRow), parameter => parameter is ActivityLogDisplayRow);

            EmptyStateTitle = "No activity recorded yet";
            EmptyStateDescription = "Audit records from the connected WCF services will appear here once actions are performed.";
        }

        public ObservableCollection<ActivityLogDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public string DraftSearchText
        {
            get => _draftSearchText;
            set => SetProperty(ref _draftSearchText, value);
        }

        public string DraftModuleFilter
        {
            get => _draftModuleFilter;
            set => SetProperty(ref _draftModuleFilter, value);
        }

        public string DraftStatusFilter
        {
            get => _draftStatusFilter;
            set => SetProperty(ref _draftStatusFilter, value);
        }

        public int TotalLogsCount
        {
            get => _totalLogsCount;
            private set => SetProperty(ref _totalLogsCount, value);
        }

        public int VisibleLogsCount
        {
            get => _visibleLogsCount;
            private set => SetProperty(ref _visibleLogsCount, value);
        }

        public int FailedLogsCount
        {
            get => _failedLogsCount;
            private set => SetProperty(ref _failedLogsCount, value);
        }

        public int WarningLogsCount
        {
            get => _warningLogsCount;
            private set => SetProperty(ref _warningLogsCount, value);
        }

        public bool HasAnyLogs
        {
            get => _hasAnyLogs;
            private set => SetProperty(ref _hasAnyLogs, value);
        }

        public bool HasVisibleLogs
        {
            get => _hasVisibleLogs;
            private set => SetProperty(ref _hasVisibleLogs, value);
        }

        public string EmptyStateTitle
        {
            get => _emptyStateTitle;
            private set => SetProperty(ref _emptyStateTitle, value);
        }

        public string EmptyStateDescription
        {
            get => _emptyStateDescription;
            private set => SetProperty(ref _emptyStateDescription, value);
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand ResetAndRefreshCommand { get; }

        public RelayCommand ApplyFiltersCommand { get; }

        public RelayCommand ClearFiltersCommand { get; }

        public RelayCommand ViewDetailsCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var logs = await _logs.GetLogsAsync(string.Empty, string.Empty, string.Empty, string.Empty, 200);
                var rows = logs
                    .OrderByDescending(item => item.CreatedAt)
                    .Select((log, index) => new ActivityLogDisplayRow(log, index + 1))
                    .ToList();

                ViewModelCollectionHelpers.ReplaceCollection(Items, rows);
                ItemsView.Refresh();
                RecalculatePresentationState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ResetAndRefreshAsync()
        {
            ClearFilters();
            await LoadAsync();
        }

        private void ApplyFilters()
        {
            _searchText = (DraftSearchText ?? string.Empty).Trim();
            _moduleFilter = (DraftModuleFilter ?? string.Empty).Trim();
            _statusFilter = ViewModelCollectionHelpers.Normalize(DraftStatusFilter);
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ClearFilters()
        {
            _searchText = string.Empty;
            _moduleFilter = string.Empty;
            _statusFilter = string.Empty;
            DraftSearchText = string.Empty;
            DraftModuleFilter = string.Empty;
            DraftStatusFilter = string.Empty;
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ShowDetails(ActivityLogDisplayRow row)
        {
            if (row == null || row.Log == null)
            {
                return;
            }

            _dialogs.ShowActivityLogDetails(row.Log);
        }

        private bool FilterLog(object parameter)
        {
            var row = parameter as ActivityLogDisplayRow;
            if (row == null)
            {
                return false;
            }

            var search = (SearchText ?? string.Empty).Trim().ToLowerInvariant();
            var module = (ModuleFilter ?? string.Empty).Trim().ToLowerInvariant();
            var status = ViewModelCollectionHelpers.Normalize(StatusFilter);
            var moduleMatch = module.Length == 0 || row.ModuleLabel.ToLowerInvariant().Contains(module);
            return moduleMatch
                && (status.Length == 0 || row.StatusKey == status)
                && (search.Length == 0 || row.SearchBlob.Contains(search));
        }

        private string SearchText => _searchText ?? string.Empty;

        private string ModuleFilter => _moduleFilter ?? string.Empty;

        private string StatusFilter => _statusFilter ?? string.Empty;

        private void RecalculatePresentationState()
        {
            var visibleRows = ItemsView.Cast<ActivityLogDisplayRow>().ToList();

            TotalLogsCount = Items.Count;
            VisibleLogsCount = visibleRows.Count;
            FailedLogsCount = visibleRows.Count(item => item.StatusKey == "failed");
            WarningLogsCount = visibleRows.Count(item => item.StatusKey == "warning");
            HasAnyLogs = TotalLogsCount > 0;
            HasVisibleLogs = VisibleLogsCount > 0;

            if (!HasAnyLogs)
            {
                EmptyStateTitle = "No activity recorded yet";
                EmptyStateDescription = "Audit records from the connected WCF services will appear here once actions are performed.";
            }
            else if (!HasVisibleLogs)
            {
                EmptyStateTitle = "No matching audit entries";
                EmptyStateDescription = "Try adjusting the module, status, or search filters to broaden the timeline.";
            }
            else
            {
                EmptyStateTitle = string.Empty;
                EmptyStateDescription = string.Empty;
            }

            StatusMessage = HasAnyLogs
                ? $"Showing {VisibleLogsCount} of {TotalLogsCount} logs. Failed: {FailedLogsCount}. Warning: {WarningLogsCount}."
                : "Audit records from the connected WCF services will appear here once actions are performed.";
        }
    }

    public sealed class SubscriptionManagementViewModel : BaseViewModel
    {
        private static readonly ChoiceDialogOption[] SubscriptionTypes =
        {
            new ChoiceDialogOption { Value = "none", Label = "None" },
            new ChoiceDialogOption { Value = "normal", Label = "Normal" },
            new ChoiceDialogOption { Value = "standard", Label = "Standard" },
            new ChoiceDialogOption { Value = "premium", Label = "Premium" }
        };

        private readonly ISubscriptionDataService _subscriptions;
        private readonly IUserDirectoryService _users;
        private readonly IDialogService _dialogs;
        private readonly INotificationService _notifications;
        private string _searchText;
        private string _typeFilter;
        private string _statusFilter;
        private string _accountStatusFilter;

        public SubscriptionManagementViewModel(
            ISubscriptionDataService subscriptions,
            IUserDirectoryService users,
            IDialogService dialogs,
            INotificationService notifications)
        {
            _subscriptions = subscriptions;
            _users = users;
            _dialogs = dialogs;
            _notifications = notifications;
            DisplayName = "Subscription Management";
            Subtitle = "Manage member plans, status, and validity windows.";

            Items = new ObservableCollection<SubscriptionDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterSubscription;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            UpdateSubscriptionCommand = new AsyncRelayCommand(UpdateSubscriptionAsync, parameter => parameter is SubscriptionDisplayRow);
        }

        public ObservableCollection<SubscriptionDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ItemsView.Refresh();
                }
            }
        }

        public string TypeFilter
        {
            get => _typeFilter;
            set
            {
                if (SetProperty(ref _typeFilter, value))
                {
                    ItemsView.Refresh();
                }
            }
        }

        public string StatusFilter
        {
            get => _statusFilter;
            set
            {
                if (SetProperty(ref _statusFilter, value))
                {
                    ItemsView.Refresh();
                }
            }
        }

        public string AccountStatusFilter
        {
            get => _accountStatusFilter;
            set
            {
                if (SetProperty(ref _accountStatusFilter, value))
                {
                    ItemsView.Refresh();
                }
            }
        }

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand UpdateSubscriptionCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var users = await _users.GetUsersAsync();
                var subscriptions = await _subscriptions.GetSubscriptionsAsync();
                var usersById = users
                    .Where(user => !string.IsNullOrWhiteSpace(user.Id))
                    .ToDictionary(user => user.Id, user => user, StringComparer.OrdinalIgnoreCase);

                var rows = subscriptions
                    .Select(subscription =>
                    {
                        User user;
                        usersById.TryGetValue(subscription.UserId ?? string.Empty, out user);
                        return new SubscriptionDisplayRow(subscription, user);
                    })
                    .Where(row => row.User != null && ViewModelCollectionHelpers.Normalize(row.User.Role) == "user")
                    .OrderBy(row => row.MemberName)
                    .ToList();

                ViewModelCollectionHelpers.ReplaceCollection(Items, rows);
                StatusMessage = $"Loaded {Items.Count} subscription rows.";
                ItemsView.Refresh();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task UpdateSubscriptionAsync(object parameter)
        {
            var row = parameter as SubscriptionDisplayRow;
            if (row == null)
            {
                return;
            }

            var choice = _dialogs.ShowChoiceDialog(
                "Update Subscription",
                $"Select a new plan for {row.MemberName} ({row.MemberEmail}).",
                SubscriptionTypes,
                row.Type);

            if (choice == null || string.Equals(choice.Value, row.Type, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var response = await _subscriptions.UpdateSubscriptionAsync(row.UserId, choice.Value);
            if (response.Success)
            {
                _notifications.ShowSuccess("Subscription updated", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Subscription update failed", response.Message);
            }
        }

        private bool FilterSubscription(object parameter)
        {
            var row = parameter as SubscriptionDisplayRow;
            if (row == null)
            {
                return false;
            }

            var search = (SearchText ?? string.Empty).Trim().ToLowerInvariant();
            var type = ViewModelCollectionHelpers.Normalize(TypeFilter);
            var status = ViewModelCollectionHelpers.Normalize(StatusFilter);
            var accountStatus = ViewModelCollectionHelpers.Normalize(AccountStatusFilter);
            var blob = $"{row.MemberName} {row.MemberEmail} {row.Type} {row.Status}".ToLowerInvariant();

            return (search.Length == 0 || blob.Contains(search))
                && (type.Length == 0 || ViewModelCollectionHelpers.Normalize(row.Type) == type)
                && (status.Length == 0 || ViewModelCollectionHelpers.Normalize(row.Status) == status)
                && (accountStatus.Length == 0 || ViewModelCollectionHelpers.Normalize(row.AccountStatus) == accountStatus);
        }
    }

    public sealed class BackupRestoreViewModel : BaseViewModel
    {
        private readonly IBackupDataService _backups;
        private readonly IDialogService _dialogs;
        private readonly INotificationService _notifications;
        private string _draftSearchText;
        private string _draftStatusFilter;
        private string _draftSortFilter = "newest";
        private string _searchText;
        private string _statusFilter;
        private string _sortFilter = "newest";
        private int _totalBackupsCount;
        private int _visibleBackupsCount;
        private int _restoredBackupsCount;
        private long _totalBackupSizeBytes;
        private string _latestBackupName;
        private bool _hasAnyBackups;
        private bool _hasVisibleBackups;
        private string _emptyStateTitle;
        private string _emptyStateDescription;

        public BackupRestoreViewModel(IBackupDataService backups, IDialogService dialogs, INotificationService notifications)
        {
            _backups = backups;
            _dialogs = dialogs;
            _notifications = notifications;
            DisplayName = "Backup & Restore";
            Subtitle = "Create snapshots, restore data, and manage backup lifecycle.";
            Items = new ObservableCollection<BackupDisplayRow>();
            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterBackup;
            ApplySort();

            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ResetAndRefreshCommand = new AsyncRelayCommand(ResetAndRefreshAsync);
            ApplyFiltersCommand = new RelayCommand(ApplyFilters);
            ClearFiltersCommand = new RelayCommand(ClearFilters);
            CreateBackupCommand = new AsyncRelayCommand(CreateBackupAsync);
            RestoreBackupCommand = new AsyncRelayCommand(RestoreBackupAsync, parameter => parameter is BackupDisplayRow);
            DeleteBackupCommand = new AsyncRelayCommand(DeleteBackupAsync, parameter => parameter is BackupDisplayRow);

            EmptyStateTitle = "No backups created yet";
            EmptyStateDescription = "Create a database snapshot to start managing recovery points from the WPF admin workspace.";
        }

        public ObservableCollection<BackupDisplayRow> Items { get; }

        public ICollectionView ItemsView { get; }

        public string DraftSearchText
        {
            get => _draftSearchText;
            set => SetProperty(ref _draftSearchText, value);
        }

        public string DraftStatusFilter
        {
            get => _draftStatusFilter;
            set => SetProperty(ref _draftStatusFilter, value);
        }

        public string DraftSortFilter
        {
            get => _draftSortFilter;
            set => SetProperty(ref _draftSortFilter, value);
        }

        public int TotalBackupsCount
        {
            get => _totalBackupsCount;
            private set => SetProperty(ref _totalBackupsCount, value);
        }

        public int VisibleBackupsCount
        {
            get => _visibleBackupsCount;
            private set => SetProperty(ref _visibleBackupsCount, value);
        }

        public int RestoredBackupsCount
        {
            get => _restoredBackupsCount;
            private set => SetProperty(ref _restoredBackupsCount, value);
        }

        public long TotalBackupSizeBytes
        {
            get => _totalBackupSizeBytes;
            private set => SetProperty(ref _totalBackupSizeBytes, value);
        }

        public string TotalBackupSizeLabel => ViewModelCollectionHelpers.FormatBytes(TotalBackupSizeBytes);

        public string LatestBackupName
        {
            get => _latestBackupName;
            private set => SetProperty(ref _latestBackupName, value);
        }

        public bool HasAnyBackups
        {
            get => _hasAnyBackups;
            private set => SetProperty(ref _hasAnyBackups, value);
        }

        public bool HasVisibleBackups
        {
            get => _hasVisibleBackups;
            private set => SetProperty(ref _hasVisibleBackups, value);
        }

        public string EmptyStateTitle
        {
            get => _emptyStateTitle;
            private set => SetProperty(ref _emptyStateTitle, value);
        }

        public string EmptyStateDescription
        {
            get => _emptyStateDescription;
            private set => SetProperty(ref _emptyStateDescription, value);
        }

        public string RestoreAdvisory => "Restoring a backup forces all users to sign in again.";

        public AsyncRelayCommand RefreshCommand { get; }

        public AsyncRelayCommand ResetAndRefreshCommand { get; }

        public RelayCommand ApplyFiltersCommand { get; }

        public RelayCommand ClearFiltersCommand { get; }

        public AsyncRelayCommand CreateBackupCommand { get; }

        public AsyncRelayCommand RestoreBackupCommand { get; }

        public AsyncRelayCommand DeleteBackupCommand { get; }

        public override async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var items = await _backups.GetBackupsAsync();
                var rows = items
                    .OrderByDescending(item => item.CreatedAt)
                    .Select((backup, index) => new BackupDisplayRow(backup, index + 1))
                    .ToList();

                ViewModelCollectionHelpers.ReplaceCollection(Items, rows);
                ApplySort();
                ItemsView.Refresh();
                RecalculatePresentationState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ResetAndRefreshAsync()
        {
            ClearFilters();
            await LoadAsync();
        }

        private void ApplyFilters()
        {
            _searchText = (DraftSearchText ?? string.Empty).Trim();
            _statusFilter = ViewModelCollectionHelpers.Normalize(DraftStatusFilter);
            _sortFilter = ViewModelCollectionHelpers.Normalize(DraftSortFilter);
            if (string.IsNullOrWhiteSpace(_sortFilter))
            {
                _sortFilter = "newest";
            }

            ApplySort();
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private void ClearFilters()
        {
            _searchText = string.Empty;
            _statusFilter = string.Empty;
            _sortFilter = "newest";
            DraftSearchText = string.Empty;
            DraftStatusFilter = string.Empty;
            DraftSortFilter = "newest";
            ApplySort();
            ItemsView.Refresh();
            RecalculatePresentationState();
        }

        private async Task CreateBackupAsync()
        {
            var response = await _backups.CreateBackupAsync();
            if (response.Success)
            {
                _notifications.ShowSuccess("Backup created", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Backup failed", response.Message);
            }
        }

        private async Task RestoreBackupAsync(object parameter)
        {
            var row = parameter as BackupDisplayRow;
            if (row == null)
            {
                return;
            }

            if (!_dialogs.Confirm("Restore Backup", $"Restore backup {row.BackupName} in {row.RestoreModeLabel.ToLowerInvariant()} mode? All users will need to sign in again."))
            {
                return;
            }

            var response = await _backups.RestoreBackupAsync(row.Id, row.RestoreMode);
            if (response.Success)
            {
                _notifications.ShowWarning("Restore triggered", $"{response.Message} All users should sign in again.");
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Restore failed", response.Message);
            }
        }

        private async Task DeleteBackupAsync(object parameter)
        {
            var row = parameter as BackupDisplayRow;
            if (row == null || !_dialogs.Confirm("Delete Backup", $"Delete backup {row.BackupName} permanently?"))
            {
                return;
            }

            var response = await _backups.DeleteBackupAsync(row.Id);
            if (response.Success)
            {
                _notifications.ShowSuccess("Backup deleted", response.Message);
                await LoadAsync();
            }
            else
            {
                _notifications.ShowError("Delete failed", response.Message);
            }
        }

        private bool FilterBackup(object parameter)
        {
            var row = parameter as BackupDisplayRow;
            if (row == null)
            {
                return false;
            }

            var search = SearchText.Trim().ToLowerInvariant();
            var status = ViewModelCollectionHelpers.Normalize(StatusFilter);
            return (search.Length == 0 || row.SearchBlob.Contains(search))
                && (status.Length == 0 || row.StatusKey == status);
        }

        private string SearchText => _searchText ?? string.Empty;

        private string StatusFilter => _statusFilter ?? string.Empty;

        private string SortFilter => _sortFilter ?? "newest";

        private void ApplySort()
        {
            var direction = SortFilter == "oldest"
                ? ListSortDirection.Ascending
                : ListSortDirection.Descending;

            ItemsView.SortDescriptions.Clear();
            ItemsView.SortDescriptions.Add(new SortDescription(nameof(BackupDisplayRow.CreatedAt), direction));
        }

        private void RecalculatePresentationState()
        {
            var visibleRows = ItemsView.Cast<BackupDisplayRow>().ToList();

            TotalBackupsCount = Items.Count;
            VisibleBackupsCount = visibleRows.Count;
            RestoredBackupsCount = visibleRows.Count(item => item.StatusKey == "restored");
            TotalBackupSizeBytes = visibleRows.Sum(item => item.SizeBytes);
            LatestBackupName = visibleRows.FirstOrDefault() != null ? visibleRows[0].BackupName : "N/A";
            HasAnyBackups = TotalBackupsCount > 0;
            HasVisibleBackups = VisibleBackupsCount > 0;
            OnPropertyChanged(nameof(TotalBackupSizeLabel));

            if (!HasAnyBackups)
            {
                EmptyStateTitle = "No backups created yet";
                EmptyStateDescription = "Create a database snapshot to start managing recovery points from the WPF admin workspace.";
            }
            else if (!HasVisibleBackups)
            {
                EmptyStateTitle = "No matching backups";
                EmptyStateDescription = "Try adjusting the status or text filters, or clear them to see the full recovery history.";
            }
            else
            {
                EmptyStateTitle = string.Empty;
                EmptyStateDescription = string.Empty;
            }

            StatusMessage = HasAnyBackups
                ? $"Showing {VisibleBackupsCount} of {TotalBackupsCount} backups. Restored: {RestoredBackupsCount}. Total size: {TotalBackupSizeLabel}."
                : "Create and manage database snapshots through the connected WCF backup service.";
        }
    }

    public sealed class ActivityLogDisplayRow
    {
        public ActivityLogDisplayRow(ActivityLog log, int rowNumber)
        {
            Log = log;
            RowNumber = rowNumber;
        }

        public ActivityLog Log { get; }

        public int RowNumber { get; }

        public string Id => Log?.Id ?? string.Empty;

        public string Module => Log?.Module ?? string.Empty;

        public string ModuleLabel => ViewModelCollectionHelpers.ToDisplayLabel(string.IsNullOrWhiteSpace(Module) ? "system" : Module);

        public string Action => Log?.Action ?? string.Empty;

        public string ActionLabel => ViewModelCollectionHelpers.ToDisplayLabel(string.IsNullOrWhiteSpace(Action) ? "recorded" : Action);

        public string StatusKey => ViewModelCollectionHelpers.GetActivityStatusKey(Log);

        public string StatusLabel => ViewModelCollectionHelpers.ToDisplayLabel(StatusKey);

        public string ActorName => string.IsNullOrWhiteSpace(Log?.PerformedBy?.Name) ? "System" : Log.PerformedBy.Name;

        public string ActorRole => string.IsNullOrWhiteSpace(Log?.PerformedBy?.Role) ? "System" : ViewModelCollectionHelpers.ToDisplayLabel(Log.PerformedBy.Role);

        public string ActorLabel => string.Format("{0} ({1})", ActorName, ActorRole);

        public string EntityId => Log?.EntityId ?? string.Empty;

        public DateTime CreatedAt => Log?.CreatedAt ?? DateTime.MinValue;

        public string SearchBlob => string.Join(
            " ",
            new[]
            {
                ModuleLabel,
                ActionLabel,
                ActorName,
                ActorRole,
                EntityId,
                Log?.EntityType ?? string.Empty
            }).ToLowerInvariant();
    }

    public sealed class BackupDisplayRow : ObservableObject
    {
        private string _restoreMode;

        public BackupDisplayRow(Backup backup, int rowNumber)
        {
            Backup = backup;
            RowNumber = rowNumber;
            _restoreMode = "replace";
        }

        public Backup Backup { get; }

        public int RowNumber { get; }

        public string Id => Backup?.Id ?? string.Empty;

        public string BackupName => Backup?.BackupName ?? "N/A";

        public string StatusKey => ViewModelCollectionHelpers.GetBackupStatusKey(Backup);

        public string StatusLabel => ViewModelCollectionHelpers.ToDisplayLabel(StatusKey);

        public long SizeBytes => Backup?.SizeBytes ?? 0;

        public string SizeLabel => ViewModelCollectionHelpers.FormatBytes(SizeBytes);

        public DateTime CreatedAt => Backup?.CreatedAt ?? DateTime.MinValue;

        public DateTime? RestoredAt => Backup?.RestoredAt;

        public string RestoreMode
        {
            get => _restoreMode;
            set
            {
                if (SetProperty(ref _restoreMode, value))
                {
                    OnPropertyChanged(nameof(RestoreModeLabel));
                }
            }
        }

        public string RestoreModeLabel => ViewModelCollectionHelpers.ToDisplayLabel(string.IsNullOrWhiteSpace(RestoreMode) ? "replace" : RestoreMode);

        public string SearchBlob => string.Format("{0} {1}", BackupName, Id).ToLowerInvariant();
    }

    public sealed class UserDisplayRow : ObservableObject
    {
        private readonly DialogCollection<ChoiceDialogOption> _roleOptions;
        private string _pendingRole;

        public UserDisplayRow(User user, int rowNumber, IEnumerable<ChoiceDialogOption> roleOptions, bool canManageRole, bool canToggleStatus, bool canDelete)
        {
            User = user;
            RowNumber = rowNumber;
            CanManageRole = canManageRole;
            CanToggleStatus = canToggleStatus;
            CanDelete = canDelete;
            _pendingRole = user != null ? user.Role : string.Empty;
            _roleOptions = new DialogCollection<ChoiceDialogOption>((roleOptions ?? Enumerable.Empty<ChoiceDialogOption>())
                .Select(option => new ChoiceDialogOption
                {
                    Value = option.Value,
                    Label = option.Label
                }));
        }

        public User User { get; }

        public int RowNumber { get; }

        public DialogCollection<ChoiceDialogOption> RoleOptions => _roleOptions;

        public string Id => User?.Id ?? string.Empty;

        public string Name => User?.Name ?? "N/A";

        public string Email => User?.Email ?? "N/A";

        public string Role => User?.Role ?? string.Empty;

        public string RoleKey => ViewModelCollectionHelpers.Normalize(Role);

        public string RoleLabel
        {
            get
            {
                switch (RoleKey)
                {
                    case "admin":
                        return "Admin";
                    case "librarian":
                        return "Librarian";
                    case "librarianassistant":
                        return "Librarian Assistant";
                    case "supplier":
                        return "Supplier";
                    case "user":
                        return "User";
                    default:
                        return string.IsNullOrWhiteSpace(Role) ? "N/A" : Role;
                }
            }
        }

        public bool IsActive => User != null && User.IsActive;

        public string AccountStatusKey => IsActive ? "active" : "inactive";

        public string AccountStatusLabel => IsActive ? "Active" : "Inactive";

        public bool CanManageRole { get; }

        public bool CanToggleStatus { get; }

        public bool CanDelete { get; }

        public string PendingRole
        {
            get => _pendingRole;
            set
            {
                if (SetProperty(ref _pendingRole, value))
                {
                    OnPropertyChanged(nameof(CanApplyRoleChange));
                }
            }
        }

        public bool CanApplyRoleChange => CanManageRole && !string.Equals(PendingRole ?? string.Empty, Role ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        public DateTime CreatedAt => User?.CreatedAt ?? DateTime.MinValue;

        public string DeletionDisabledReason
        {
            get
            {
                if (CanDelete)
                {
                    return "Delete account";
                }

                if (RoleKey == "admin")
                {
                    return "Admin account cannot be deleted";
                }

                return "You cannot delete your own account";
            }
        }
    }

    public sealed class OrderDisplayRow
    {
        public OrderDisplayRow(Order order, int rowNumber)
        {
            Order = order;
            RowNumber = rowNumber;
        }

        public int RowNumber { get; }

        public Order Order { get; }

        public string OrderId => Order?.Id ?? string.Empty;

        public string DisplayOrderId
        {
            get
            {
                if (string.IsNullOrWhiteSpace(OrderId))
                {
                    return "N/A";
                }

                return OrderId.Length > 10
                    ? OrderId.Substring(OrderId.Length - 10).ToUpperInvariant()
                    : OrderId.ToUpperInvariant();
            }
        }

        public string SupplierName => Order?.SupplierSnapshot?.Name ?? "N/A";

        public string SupplierEmail => Order?.SupplierSnapshot?.Email ?? "N/A";

        public string Status => Order?.Status ?? "N/A";

        public string StatusKey => ViewModelCollectionHelpers.Normalize(Status);

        public string StatusLabel
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Status))
                {
                    return "Unknown";
                }

                var normalized = Status.Replace("_", " ").Trim().ToLowerInvariant();
                return string.Join(" ", normalized.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(token => char.ToUpperInvariant(token[0]) + token.Substring(1)));
            }
        }

        public int RequestedQuantity => (Order?.OrderItems ?? new List<OrderItem>()).Sum(item => Math.Max(0, item.RequestedQuantity));

        public int AvailableQuantity => (Order?.OrderItems ?? new List<OrderItem>()).Sum(item => Math.Max(0, item.AvailableQuantity));

        public int ItemCount => (Order?.OrderItems ?? new List<OrderItem>()).Count;

        public double TotalPrice
        {
            get
            {
                if (Order == null)
                {
                    return 0;
                }

                if (Order.PayableTotal > 0)
                {
                    return Order.PayableTotal;
                }

                return (Order.OrderItems ?? new List<OrderItem>())
                    .Sum(item => Math.Max(0, item.AvailableQuantity) * Math.Max(0, item.PricePerUnit));
            }
        }

        public DateTime UpdatedAt => Order?.UpdatedAt ?? DateTime.MinValue;
    }

    public sealed class BorrowDisplayRow
    {
        public BorrowDisplayRow(BorrowBook borrow)
        {
            Borrow = borrow;
            DisplayStatus = ResolveDisplayStatus(borrow);
        }

        public BorrowBook Borrow { get; }

        public string UserName => Borrow?.UserSnapshot?.Name ?? "N/A";

        public string BookId => Borrow?.BookId ?? string.Empty;

        public string Title => Borrow?.BookSnapshot?.Title ?? "N/A";

        public string Author => Borrow?.BookSnapshot?.Author ?? "N/A";

        public string Isbn => Borrow?.BookSnapshot?.Isbn ?? "N/A";

        public double Price => Borrow?.BookSnapshot?.Price ?? 0;

        public DateTime BorrowDate => Borrow?.BorrowDate ?? DateTime.MinValue;

        public DateTime DueDate => Borrow?.DueDate ?? DateTime.MinValue;

        public DateTime? ReturnDate => Borrow?.ReturnDate;

        public string DisplayStatus { get; }

        private static string ResolveDisplayStatus(BorrowBook borrow)
        {
            if (borrow == null)
            {
                return "UNKNOWN";
            }

            if (ViewModelCollectionHelpers.IsReturnedBorrow(borrow))
            {
                return "RETURNED";
            }

            if (ViewModelCollectionHelpers.IsOverdueBorrow(borrow))
            {
                return "OVERDUE";
            }

            return string.IsNullOrWhiteSpace(borrow.Status) ? "ACTIVE" : borrow.Status.ToUpperInvariant();
        }
    }

    public sealed class SubscriptionDisplayRow
    {
        public SubscriptionDisplayRow(Subscription subscription, User user)
        {
            Subscription = subscription;
            User = user;
        }

        public Subscription Subscription { get; }

        public User User { get; }

        public string UserId => Subscription?.UserId ?? User?.Id ?? string.Empty;

        public string MemberName => User?.Name ?? "N/A";

        public string MemberEmail => User?.Email ?? "N/A";

        public string AccountStatus => User != null && User.IsActive ? "ACTIVE" : "INACTIVE";

        public string Type => Subscription?.Type ?? "none";

        public string Status => Subscription?.Status ?? "NONE";

        public int MaxBorrowLimit => Subscription?.MaxBorrowLimit ?? 0;

        public int MaxReservationLimit => Subscription?.MaxReservationLimit ?? 0;

        public double PlanPrice => Subscription?.PlanPrice ?? 0;

        public DateTime? StartDate => Subscription?.StartDate;

        public DateTime? EndDate => Subscription?.EndDate;

        public string UpdatedByStaffName => Subscription?.UpdatedByStaffName ?? "SYSTEM";

        public string UpdatedByRole => Subscription?.UpdatedByRole ?? "SYSTEM";
    }

    internal static class ViewModelCollectionHelpers
    {
        public static void ReplaceCollection<T>(ObservableCollection<T> target, IEnumerable<T> source)
        {
            target.Clear();
            foreach (var item in source ?? Enumerable.Empty<T>())
            {
                target.Add(item);
            }
        }

        public static string Normalize(string value)
        {
            return (value ?? string.Empty).Trim().ToLowerInvariant();
        }

        public static bool IsStaffRole(string role)
        {
            var normalized = Normalize(role);
            return normalized == "librarian" || normalized == "librarianassistant";
        }

        public static bool IsClosedReservation(string status)
        {
            var normalized = Normalize(status);
            return normalized == "fulfilled" || normalized == "cancelled" || normalized == "expired" || normalized == "rejected";
        }

        public static DateTime? GetReservationDisplayExpiry(Reservation reservation)
        {
            if (reservation == null)
            {
                return null;
            }

            return reservation.PendingExpiresAt
                ?? reservation.ReservedUntil
                ?? reservation.FulfilledAt;
        }

        public static bool IsReturnedBorrow(BorrowBook borrow)
        {
            return borrow != null
                && (borrow.ReturnDate != null || Normalize(borrow.Status) == "returned");
        }

        public static bool IsOverdueBorrow(BorrowBook borrow)
        {
            return borrow != null
                && !IsReturnedBorrow(borrow)
                && Normalize(borrow.Status) == "active"
                && borrow.DueDate < DateTime.Now;
        }

        public static string ToDisplayLabel(string value)
        {
            var normalized = (value ?? string.Empty)
                .Replace("_", " ")
                .Replace("-", " ")
                .Trim()
                .ToLowerInvariant();

            if (normalized.Length == 0)
            {
                return "N/A";
            }

            return string.Join(
                " ",
                normalized
                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(token => char.ToUpperInvariant(token[0]) + token.Substring(1)));
        }

        public static string GetActivityStatusKey(ActivityLog log)
        {
            var blob = string.Join(
                " ",
                new[]
                {
                    log?.Action,
                    log?.Module,
                    log?.EntityType
                }).ToLowerInvariant();

            if (blob.Contains("fail") || blob.Contains("error") || blob.Contains("denied") || blob.Contains("invalid"))
            {
                return "failed";
            }

            if (blob.Contains("warn") || blob.Contains("overdue") || blob.Contains("expired"))
            {
                return "warning";
            }

            if (blob.Contains("create")
                || blob.Contains("update")
                || blob.Contains("delete")
                || blob.Contains("restore")
                || blob.Contains("issue")
                || blob.Contains("return")
                || blob.Contains("reserve")
                || blob.Contains("confirm")
                || blob.Contains("deliver")
                || blob.Contains("process")
                || blob.Contains("collect"))
            {
                return "success";
            }

            return "info";
        }

        public static string GetBackupStatusKey(Backup backup)
        {
            if (backup != null && backup.RestoredAt != null)
            {
                return "restored";
            }

            var status = Normalize(backup?.Status);
            return status.Length == 0 ? "created" : status;
        }

        public static string FormatBytes(long bytes)
        {
            var units = new[] { "B", "KB", "MB", "GB", "TB" };
            double value = Math.Max(0, bytes);
            var unitIndex = 0;

            while (value >= 1024 && unitIndex < units.Length - 1)
            {
                value /= 1024;
                unitIndex++;
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                unitIndex == 0 ? "{0:0} {1}" : "{0:0.##} {1}",
                value,
                units[unitIndex]);
        }

        public static string GetBookLocationSummary(Book book)
        {
            var copies = book != null ? book.Copies ?? Enumerable.Empty<Copy>() : Enumerable.Empty<Copy>();
            var preferredCopy = copies.FirstOrDefault(copy =>
                !string.Equals(copy.Section, "NOT_ASSIGNED", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(copy.ShelfNo, "NOT_ASSIGNED", StringComparison.OrdinalIgnoreCase))
                ?? copies.FirstOrDefault();

            if (preferredCopy == null)
            {
                return "N/A";
            }

            var section = string.IsNullOrWhiteSpace(preferredCopy.Section) ? "NOT_ASSIGNED" : preferredCopy.Section;
            var shelfNo = string.IsNullOrWhiteSpace(preferredCopy.ShelfNo) ? "NOT_ASSIGNED" : preferredCopy.ShelfNo;

            if (section == "NOT_ASSIGNED" && shelfNo == "NOT_ASSIGNED")
            {
                return "Not assigned";
            }

            return string.Format("{0} / {1}", section, shelfNo);
        }
    }
}
