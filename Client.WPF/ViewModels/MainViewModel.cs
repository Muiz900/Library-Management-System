using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Client.WPF.Infrastructure;
using Client.WPF.Models;
using Client.WPF.Services.Dialogs;
using Client.WPF.Services.Navigation;
using Client.WPF.Services.Notifications;
using Client.WPF.Services.Wcf;
using Server.DTOs;

namespace Client.WPF.ViewModels
{
    public sealed class MainViewModel : BaseViewModel
    {
        private readonly ServiceLocator _services;
        private readonly IAppSession _session;
        private readonly INavigationService _navigation;
        private readonly INotificationService _notifications;
        private readonly IThemeService _themeService;
        private readonly IDialogService _dialogs;
        private BaseViewModel _currentViewModel;
        private string _currentTime;
        private string _currentDate;
        private bool _isAuthenticated;

        public MainViewModel(
            ServiceLocator services,
            IAppSession session,
            INavigationService navigation,
            INotificationService notifications,
            IThemeService themeService,
            IDialogService dialogs)
        {
            _services = services;
            _session = session;
            _navigation = navigation;
            _notifications = notifications;
            _themeService = themeService;
            _dialogs = dialogs;

            DisplayName = "Library Nexus";
            Subtitle = "Modern WPF shell preserving WCF and SOAP compatibility.";
            NavigationItems = new ObservableCollection<NavigationItem>();
            Notifications = notifications.Notifications;

            NavigateCommand = new AsyncRelayCommand(parameter => NavigateAsync(parameter?.ToString()), parameter => IsAuthenticated && parameter != null);
            ToggleThemeCommand = new RelayCommand(() => _themeService.ToggleTheme());
            CycleAccentCommand = new RelayCommand(() => _themeService.CycleAccent());
            UpdateCredentialsCommand = new AsyncRelayCommand(UpdateCredentialsAsync, () => IsAuthenticated);
            AddAccountCommand = new AsyncRelayCommand(AddAccountAsync, () => IsAdmin);
            LogoutCommand = new AsyncRelayCommand(LogoutAsync, () => IsAuthenticated);

            _navigation.Navigated += Navigation_Navigated;
            BuildClock();
            ShowLogin();
        }

        public ObservableCollection<NavigationItem> NavigationItems { get; }

        public ObservableCollection<ToastNotification> Notifications { get; }

        public BaseViewModel CurrentViewModel
        {
            get => _currentViewModel;
            private set => SetProperty(ref _currentViewModel, value);
        }

        public string CurrentTime
        {
            get => _currentTime;
            private set => SetProperty(ref _currentTime, value);
        }

        public string CurrentDate
        {
            get => _currentDate;
            private set => SetProperty(ref _currentDate, value);
        }

        public bool IsAuthenticated
        {
            get => _isAuthenticated;
            private set => SetProperty(ref _isAuthenticated, value);
        }

        public string UserName => string.IsNullOrWhiteSpace(_session.UserName) ? "Guest" : _session.UserName;

        public string RoleLabel => PrettyRole(_session.Role);

        public AsyncRelayCommand NavigateCommand { get; }

        public RelayCommand ToggleThemeCommand { get; }

        public RelayCommand CycleAccentCommand { get; }

        public AsyncRelayCommand UpdateCredentialsCommand { get; }

        public AsyncRelayCommand AddAccountCommand { get; }

        public AsyncRelayCommand LogoutCommand { get; }

        public bool IsAdmin => NormalizeRole(_session.Role) == "admin";

        public bool IsStaff => NormalizeRole(_session.Role) == "librarian" || NormalizeRole(_session.Role) == "librarianassistant";

        private void BuildClock()
        {
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            timer.Tick += (s, e) =>
            {
                var now = DateTime.Now;
                CurrentTime = now.ToString("hh:mm tt");
                CurrentDate = now.ToString("MMM dd, yyyy");
            };
            timer.Start();
        }

        private void ShowLogin()
        {
            var loginViewModel = new LoginViewModel(
                _services.Resolve<IAuthenticationService>(),
                _notifications);
            loginViewModel.Authenticated += LoginViewModel_Authenticated;
            CurrentViewModel = loginViewModel;
            IsAuthenticated = false;
            RefreshShellCommands();
        }

        private async void LoginViewModel_Authenticated(LoginResponse response)
        {
            _session.Token = response.Token;
            _session.Role = response.Role;
            _session.UserName = response.UserName;
            _session.CurrentUser = await _services.Resolve<IAuthenticationService>().GetUserAsync();

            BuildNavigationForRole(_session.Role);
            _navigation.Configure(CreateViewModelAsync);
            IsAuthenticated = true;
            OnPropertyChanged(nameof(UserName));
            OnPropertyChanged(nameof(RoleLabel));
            OnPropertyChanged(nameof(IsAdmin));
            OnPropertyChanged(nameof(IsStaff));
            RefreshShellCommands();

            await NavigateAsync(GetInitialRouteForRole(_session.Role));
        }

        private async Task NavigateAsync(string route)
        {
            if (string.IsNullOrWhiteSpace(route))
            {
                return;
            }

            await _navigation.NavigateAsync(route);
            foreach (var item in NavigationItems)
            {
                item.IsSelected = string.Equals(item.Route, route, StringComparison.OrdinalIgnoreCase);
            }
        }

        private void Navigation_Navigated(object sender, EventArgs e)
        {
            CurrentViewModel = _navigation.CurrentViewModel;
            DisplayName = CurrentViewModel?.DisplayName ?? "Library Nexus";
            Subtitle = CurrentViewModel?.Subtitle ?? "Modern WPF shell preserving WCF and SOAP compatibility.";
        }

        private async Task<BaseViewModel> CreateViewModelAsync(string route)
        {
            BaseViewModel viewModel;
            switch (route)
            {
                case "Dashboard":
                    viewModel = new DashboardViewModel(
                        _session,
                        _services.Resolve<IUserDirectoryService>(),
                        _services.Resolve<IBookCatalogService>(),
                        _services.Resolve<IOrderDataService>(),
                        _services.Resolve<IBorrowDataService>(),
                        _services.Resolve<IReservationDataService>(),
                        _services.Resolve<IFineDataService>(),
                        _services.Resolve<IActivityLogDataService>());
                    break;
                case "Books":
                    viewModel = new BooksViewModel(
                        _session,
                        _services.Resolve<IBookCatalogService>(),
                        _services.Resolve<IBorrowDataService>(),
                        _services.Resolve<IDialogService>(),
                        _notifications);
                    break;
                case "Users":
                    viewModel = new UsersViewModel(
                        _session,
                        _services.Resolve<IUserDirectoryService>(),
                        _services.Resolve<IDialogService>(),
                        _notifications);
                    break;
                case "Orders":
                    viewModel = new OrdersViewModel(
                        _session,
                        _services.Resolve<IOrderDataService>(),
                        _services.Resolve<IUserDirectoryService>(),
                        _services.Resolve<IDialogService>(),
                        _notifications);
                    break;
                case "Activity Logs":
                    viewModel = new ActivityLogsViewModel(
                        _services.Resolve<IActivityLogDataService>(),
                        _services.Resolve<IDialogService>());
                    break;
                case "Backups":
                    viewModel = new BackupRestoreViewModel(_services.Resolve<IBackupDataService>(), _services.Resolve<IDialogService>(), _notifications);
                    break;
                case "My Borrowed Books":
                    viewModel = new BorrowManagementViewModel(
                        _session,
                        _services.Resolve<IBorrowDataService>(),
                        _services.Resolve<IDialogService>(),
                        route == "My Borrowed Books");
                    break;
                case "Reservations":
                case "My Reservations":
                    viewModel = new ReservationManagementViewModel(
                        _session,
                        _services.Resolve<IReservationDataService>(),
                        _services.Resolve<IDialogService>(),
                        _notifications,
                        route == "My Reservations");
                    break;
                case "Fine Collection":
                case "My Fines":
                    viewModel = new FineManagementViewModel(
                        _session,
                        _services.Resolve<IFineDataService>(),
                        _services.Resolve<IDialogService>(),
                        _notifications,
                        route == "My Fines");
                    break;
                case "Subscriptions":
                    viewModel = new SubscriptionManagementViewModel(
                        _services.Resolve<ISubscriptionDataService>(),
                        _services.Resolve<IUserDirectoryService>(),
                        _services.Resolve<IDialogService>(),
                        _notifications);
                    break;
                default:
                    viewModel = new DashboardViewModel(
                        _session,
                        _services.Resolve<IUserDirectoryService>(),
                        _services.Resolve<IBookCatalogService>(),
                        _services.Resolve<IOrderDataService>(),
                        _services.Resolve<IBorrowDataService>(),
                        _services.Resolve<IReservationDataService>(),
                        _services.Resolve<IFineDataService>(),
                        _services.Resolve<IActivityLogDataService>());
                    break;
            }

            await viewModel.LoadAsync();
            return viewModel;
        }

        private void BuildNavigationForRole(string role)
        {
            NavigationItems.Clear();
            AddNavigation("Dashboard", "Dashboard", "\uE80F", "Futuristic operational overview.");

            var normalizedRole = NormalizeRole(role);
            var isAdmin = normalizedRole == "admin";
            var isStaff = normalizedRole == "librarian" || normalizedRole == "librarianassistant";
            var isLibrarian = normalizedRole == "librarian";
            var isSupplier = normalizedRole == "supplier";
            var isUser = normalizedRole == "user";

            if (isStaff || isUser)
            {
                AddNavigation("Books", "Books", "\uE8D4", "Catalog exploration and inventory intelligence.");
            }

            if (isStaff)
            {
                AddNavigation("Reservations", "Reservations", "\uE8AB", "Reservation approvals and queue handling.");
                AddNavigation("Fine Collection", "Fine Collection", "\uE8A1", "Fine review and collection desk.");
                if (isLibrarian)
                {
                    AddNavigation("Subscriptions", "Subscriptions", "\uE7BF", "Membership and plan visibility.");
                }
            }

            if (isAdmin || isSupplier)
            {
                AddNavigation("Orders", "Orders", "\uE7BF", "Procurement and supplier workflows.");
            }

            if (isAdmin)
            {
                AddNavigation("Users", "Users", "\uE716", "Account governance and access control.");
                AddNavigation("Activity Logs", "Activity Logs", "\uE81C", "Audit streams and security visibility.");
                AddNavigation("Backups", "Backups", "\uE7B8", "Backup creation and restore operations.");
            }
            else if (isStaff)
            {
                AddNavigation("Activity Logs", "Activity Logs", "\uE81C", "Audit streams and security visibility.");
            }

            if (isUser)
            {
                AddNavigation("My Borrowed Books", "My Borrowed Books", "\uE8D2", "Personal circulation timeline.");
                AddNavigation("My Reservations", "My Reservations", "\uE8AB", "Reservation progress and pickup state.");
                AddNavigation("My Fines", "My Fines", "\uE8A1", "Outstanding and paid fine history.");
            }
        }

        private void AddNavigation(string route, string label, string glyph, string subtitle)
        {
            NavigationItems.Add(new NavigationItem
            {
                Route = route,
                Label = label,
                Glyph = glyph,
                Subtitle = subtitle
            });
        }

        private string GetInitialRouteForRole(string role)
        {
            var normalizedRole = NormalizeRole(role);
            if (normalizedRole == "supplier")
            {
                return "Orders";
            }

            if (normalizedRole == "librarian" || normalizedRole == "librarianassistant")
            {
                return "Books";
            }

            return "Dashboard";
        }

        private async Task UpdateCredentialsAsync()
        {
            var request = _dialogs.ShowUpdatePasswordDialog();
            if (request == null)
            {
                return;
            }

            var response = await _services.Resolve<IAuthenticationService>().UpdatePasswordAsync(request);
            if (response.Success)
            {
                _notifications.ShowSuccess("Credentials updated", response.Message);
            }
            else
            {
                _notifications.ShowError("Credential update failed", response.Message);
            }
        }

        private async Task AddAccountAsync()
        {
            var request = _dialogs.ShowAddAccountDialog();
            if (request == null)
            {
                return;
            }

            var response = await _services.Resolve<IUserDirectoryService>().CreateUserAsync(request);
            if (response.Success)
            {
                _notifications.ShowSuccess("Account created", response.Message);
                var currentUsersView = CurrentViewModel as UsersViewModel;
                if (currentUsersView != null)
                {
                    await currentUsersView.LoadAsync();
                }
            }
            else
            {
                _notifications.ShowError("Account creation failed", response.Message);
            }
        }

        private async Task LogoutAsync()
        {
            var response = await _services.Resolve<IAuthenticationService>().LogoutAsync();
            if (!response.Success)
            {
                _notifications.ShowWarning("Logout warning", response.Message);
            }

            _session.Clear();
            NavigationItems.Clear();
            IsAuthenticated = false;
            OnPropertyChanged(nameof(UserName));
            OnPropertyChanged(nameof(RoleLabel));
            OnPropertyChanged(nameof(IsAdmin));
            OnPropertyChanged(nameof(IsStaff));
            RefreshShellCommands();
            _notifications.ShowInfo("Signed out", "You have returned to the secure login experience.");
            ShowLogin();
        }

        private void RefreshShellCommands()
        {
            NavigateCommand.RaiseCanExecuteChanged();
            UpdateCredentialsCommand.RaiseCanExecuteChanged();
            AddAccountCommand.RaiseCanExecuteChanged();
            LogoutCommand.RaiseCanExecuteChanged();
        }

        private static string NormalizeRole(string role)
        {
            return (role ?? string.Empty).Trim().ToLowerInvariant();
        }

        private static string PrettyRole(string role)
        {
            switch (NormalizeRole(role))
            {
                case "admin":
                    return "Admin";
                case "librarian":
                    return "Librarian";
                case "librarianassistant":
                    return "Assistant";
                case "supplier":
                    return "Supplier";
                case "user":
                    return "Reader";
                default:
                    return "Guest";
            }
        }
    }
}
