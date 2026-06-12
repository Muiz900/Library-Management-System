using System.Collections.Generic;
using System.Threading.Tasks;
using Server.Contracts;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.Services.Wcf
{
    public interface IAuthenticationService
    {
        Task<LoginResponse> LoginAsync(string email, string password);
        Task<BaseResponse> LogoutAsync();
        Task<User> GetUserAsync();
        Task<BaseResponse> UpdatePasswordAsync(UpdatePasswordRequest request);
    }

    public sealed class AuthenticationService : IAuthenticationService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public AuthenticationService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public Task<LoginResponse> LoginAsync(string email, string password)
        {
            return _executor.ExecuteAsync<IAuthService, LoginResponse>(
                WcfEndpoints.AuthService,
                service => service.LoginAsync(new LoginRequest
                {
                    Email = email,
                    Password = password
                }));
        }

        public Task<BaseResponse> LogoutAsync()
        {
            return _executor.ExecuteAuthorizedAsync<IAuthService, BaseResponse>(
                WcfEndpoints.AuthService,
                _session.Token,
                service => service.LogoutAsync());
        }

        public async Task<User> GetUserAsync()
        {
            var response = await _executor.ExecuteAuthorizedAsync<IAuthService, GetUserResponse>(
                WcfEndpoints.AuthService,
                _session.Token,
                service => service.GetUserAsync());
            return response.User;
        }

        public Task<BaseResponse> UpdatePasswordAsync(UpdatePasswordRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IAuthService, BaseResponse>(
                WcfEndpoints.AuthService,
                _session.Token,
                service => service.UpdatePasswordAsync(request));
        }
    }

    public interface IUserDirectoryService
    {
        Task<IList<User>> GetUsersAsync();
        Task<UserActionResponse> CreateUserAsync(CreateUserAccountRequest request);
        Task<UserActionResponse> UpdateUserAsync(UpdateUserAccountRequest request);
        Task<UserActionResponse> ToggleUserStatusAsync(string id, bool isActive);
        Task<BaseResponse> DeleteUserAsync(string id);
    }

    public sealed class UserDirectoryService : IUserDirectoryService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public UserDirectoryService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<User>> GetUsersAsync()
        {
            var response = await _executor.ExecuteAuthorizedAsync<IUserService, GetAllUsersResponse>(
                WcfEndpoints.UserService,
                _session.Token,
                service => service.GetAllUsersAsync());
            return response.Users ?? new List<User>();
        }

        public Task<UserActionResponse> CreateUserAsync(CreateUserAccountRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IUserService, UserActionResponse>(
                WcfEndpoints.UserService,
                _session.Token,
                service => service.CreateUserAccountByAdminAsync(request));
        }

        public Task<UserActionResponse> UpdateUserAsync(UpdateUserAccountRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IUserService, UserActionResponse>(
                WcfEndpoints.UserService,
                _session.Token,
                service => service.UpdateUserAccountByAdminAsync(request));
        }

        public Task<UserActionResponse> ToggleUserStatusAsync(string id, bool isActive)
        {
            return _executor.ExecuteAuthorizedAsync<IUserService, UserActionResponse>(
                WcfEndpoints.UserService,
                _session.Token,
                service => service.ToggleUserStatusAsync(new ToggleUserStatusRequest
                {
                    Id = id,
                    IsActive = isActive
                }));
        }

        public Task<BaseResponse> DeleteUserAsync(string id)
        {
            return _executor.ExecuteAuthorizedAsync<IUserService, BaseResponse>(
                WcfEndpoints.UserService,
                _session.Token,
                service => service.DeleteUserAccountAsync(id));
        }
    }

    public interface IBookCatalogService
    {
        Task<IList<Book>> GetBooksAsync();
        Task<BookActionResponse> CreateBookAsync(CreateBookRequest request);
        Task<BookActionResponse> UpdateBookAsync(UpdateBookRequest request);
        Task<BaseResponse> DeleteBookAsync(string bookId);
        Task<BookActionResponse> AddBookCopiesAsync(AddBookCopiesRequest request);
        Task<CopyActionResponse> UpdateCopyConditionAsync(UpdateCopyConditionRequest request);
        Task<CopyActionResponse> UpdateCopyLocationAsync(UpdateCopyLocationRequest request);
        Task<CopyDeleteResponse> DeleteBookCopyAsync(string copyId);
        Task<ReservationActionResponse> ReserveBookAsync(string bookId);
    }

    public sealed class BookCatalogService : IBookCatalogService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public BookCatalogService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<Book>> GetBooksAsync()
        {
            var response = await _executor.ExecuteAuthorizedAsync<IBookService, GetAllBooksResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.GetAllBooksAsync());
            return response.Books ?? new List<Book>();
        }

        public Task<BookActionResponse> CreateBookAsync(CreateBookRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IBookService, BookActionResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.CreateBookAsync(request));
        }

        public Task<BookActionResponse> UpdateBookAsync(UpdateBookRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IBookService, BookActionResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.UpdateBookAsync(request));
        }

        public Task<BaseResponse> DeleteBookAsync(string bookId)
        {
            return _executor.ExecuteAuthorizedAsync<IBookService, BaseResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.DeleteBookAsync(bookId));
        }

        public Task<BookActionResponse> AddBookCopiesAsync(AddBookCopiesRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IBookService, BookActionResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.AddBookCopiesAsync(request));
        }

        public Task<CopyActionResponse> UpdateCopyConditionAsync(UpdateCopyConditionRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IBookService, CopyActionResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.UpdateCopyConditionAsync(request));
        }

        public Task<CopyActionResponse> UpdateCopyLocationAsync(UpdateCopyLocationRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IBookService, CopyActionResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.UpdateCopyLocationAsync(request));
        }

        public Task<CopyDeleteResponse> DeleteBookCopyAsync(string copyId)
        {
            return _executor.ExecuteAuthorizedAsync<IBookService, CopyDeleteResponse>(
                WcfEndpoints.BookService,
                _session.Token,
                service => service.DeleteBookCopyAsync(copyId));
        }

        public Task<ReservationActionResponse> ReserveBookAsync(string bookId)
        {
            return _executor.ExecuteAuthorizedAsync<IReservationService, ReservationActionResponse>(
                WcfEndpoints.ReservationService,
                _session.Token,
                service => service.CreateReservationAsync(new CreateReservationRequest
                {
                    BookId = bookId
                }));
        }
    }

    public interface IOrderDataService
    {
        Task<IList<Order>> GetOrdersAsync(bool isAdmin);
        Task<OrderActionResponse> CreateOrderAsync(CreateOrderRequest request);
        Task<OrderActionResponse> ProcessOrderAsync(ProcessOrderRequest request);
        Task<OrderActionResponse> MarkDeliveredAsync(string orderId);
        Task<OrderActionResponse> ConfirmOrderAsync(string orderId);
    }

    public sealed class OrderDataService : IOrderDataService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public OrderDataService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<Order>> GetOrdersAsync(bool isAdmin)
        {
            var response = isAdmin
                ? await _executor.ExecuteAuthorizedAsync<IOrderService, OrderListResponse>(WcfEndpoints.OrderService, _session.Token, service => service.GetOrdersForAdminAsync())
                : await _executor.ExecuteAuthorizedAsync<IOrderService, OrderListResponse>(WcfEndpoints.OrderService, _session.Token, service => service.GetAssignedOrdersForSupplierAsync());
            return response.Orders ?? new List<Order>();
        }

        public Task<OrderActionResponse> CreateOrderAsync(CreateOrderRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IOrderService, OrderActionResponse>(
                WcfEndpoints.OrderService,
                _session.Token,
                service => service.CreateOrderAsync(request));
        }

        public Task<OrderActionResponse> ProcessOrderAsync(ProcessOrderRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IOrderService, OrderActionResponse>(
                WcfEndpoints.OrderService,
                _session.Token,
                service => service.ProcessOrderBySupplierAsync(request));
        }

        public Task<OrderActionResponse> MarkDeliveredAsync(string orderId)
        {
            return _executor.ExecuteAuthorizedAsync<IOrderService, OrderActionResponse>(
                WcfEndpoints.OrderService,
                _session.Token,
                service => service.MarkOrderDeliveredAsync(new MarkOrderDeliveredRequest
                {
                    OrderId = orderId
                }));
        }

        public Task<OrderActionResponse> ConfirmOrderAsync(string orderId)
        {
            return _executor.ExecuteAuthorizedAsync<IOrderService, OrderActionResponse>(
                WcfEndpoints.OrderService,
                _session.Token,
                service => service.ConfirmOrderByAdminAsync(new ConfirmOrderRequest
                {
                    OrderId = orderId
                }));
        }
    }

    public interface IBorrowDataService
    {
        Task<IList<BorrowBook>> GetBorrowsAsync(bool onlyMine);
        Task<BorrowSummaryResponse> RecordBorrowAsync(string bookId, string email);
        Task<BorrowSummaryResponse> ReturnBorrowAsync(UpdateBorrowRecordRequest request);
    }

    public sealed class BorrowDataService : IBorrowDataService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public BorrowDataService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<BorrowBook>> GetBorrowsAsync(bool onlyMine)
        {
            var response = onlyMine
                ? await _executor.ExecuteAuthorizedAsync<IBorrowService, BorrowListResponse>(WcfEndpoints.BorrowService, _session.Token, service => service.GetMyBorrowRecordsAsync())
                : await _executor.ExecuteAuthorizedAsync<IBorrowService, BorrowListResponse>(WcfEndpoints.BorrowService, _session.Token, service => service.GetAllBorrowRecordsAsync());
            return response.Borrows ?? new List<BorrowBook>();
        }

        public Task<BorrowSummaryResponse> RecordBorrowAsync(string bookId, string email)
        {
            return _executor.ExecuteAuthorizedAsync<IBorrowService, BorrowSummaryResponse>(
                WcfEndpoints.BorrowService,
                _session.Token,
                service => service.RecordBookAsync(new RecordBookRequest
                {
                    BookId = bookId,
                    Email = email
                }));
        }

        public Task<BorrowSummaryResponse> ReturnBorrowAsync(UpdateBorrowRecordRequest request)
        {
            return _executor.ExecuteAuthorizedAsync<IBorrowService, BorrowSummaryResponse>(
                WcfEndpoints.BorrowService,
                _session.Token,
                service => service.UpdateRecordAsync(request));
        }
    }

    public interface IReservationDataService
    {
        Task<IList<Reservation>> GetReservationsAsync(bool onlyMine);
        Task<ReservationActionResponse> UpdateStatusAsync(string id, string status, string cancelReason = null);
    }

    public sealed class ReservationDataService : IReservationDataService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public ReservationDataService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<Reservation>> GetReservationsAsync(bool onlyMine)
        {
            var response = onlyMine
                ? await _executor.ExecuteAuthorizedAsync<IReservationService, ReservationListResponse>(WcfEndpoints.ReservationService, _session.Token, service => service.GetMyReservationsAsync())
                : await _executor.ExecuteAuthorizedAsync<IReservationService, ReservationListResponse>(WcfEndpoints.ReservationService, _session.Token, service => service.GetAllReservationsAsync());
            return response.Reservations ?? new List<Reservation>();
        }

        public Task<ReservationActionResponse> UpdateStatusAsync(string id, string status, string cancelReason = null)
        {
            return _executor.ExecuteAuthorizedAsync<IReservationService, ReservationActionResponse>(
                WcfEndpoints.ReservationService,
                _session.Token,
                service => service.UpdateReservationStatusAsync(new UpdateReservationStatusRequest
                {
                    Id = id,
                    Status = status,
                    CancelReason = cancelReason
                }));
        }
    }

    public interface IFineDataService
    {
        Task<IList<FineRecordDto>> GetFinesAsync(bool onlyMine);
        Task<IList<FineRecordDto>> GetFineHistoryAsync();
        Task<FineActionResponse> PayFineAsync(string fineId);
        Task<CollectFineResponse> CollectFineAsync(string borrowId);
    }

    public sealed class FineDataService : IFineDataService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public FineDataService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<FineRecordDto>> GetFinesAsync(bool onlyMine)
        {
            var response = onlyMine
                ? await _executor.ExecuteAuthorizedAsync<IFineService, FineListResponse>(WcfEndpoints.FineService, _session.Token, service => service.GetMyFineRecordsAsync())
                : await _executor.ExecuteAuthorizedAsync<IFineService, FineListResponse>(WcfEndpoints.FineService, _session.Token, service => service.GetOutstandingFinesAsync());
            return response.Fines ?? new List<FineRecordDto>();
        }

        public async Task<IList<FineRecordDto>> GetFineHistoryAsync()
        {
            var response = await _executor.ExecuteAuthorizedAsync<IFineService, FineListResponse>(
                WcfEndpoints.FineService,
                _session.Token,
                service => service.GetFineHistoryAsync(string.Empty, string.Empty, string.Empty));
            return response.Fines ?? new List<FineRecordDto>();
        }

        public Task<FineActionResponse> PayFineAsync(string fineId)
        {
            return _executor.ExecuteAuthorizedAsync<IFineService, FineActionResponse>(
                WcfEndpoints.FineService,
                _session.Token,
                service => service.PayFineAsync(new PayFineRequest { FineId = fineId }));
        }

        public Task<CollectFineResponse> CollectFineAsync(string borrowId)
        {
            return _executor.ExecuteAuthorizedAsync<IFineService, CollectFineResponse>(
                WcfEndpoints.FineService,
                _session.Token,
                service => service.CollectFineByBorrowIdAsync(new CollectFineByBorrowIdRequest { BorrowId = borrowId }));
        }
    }

    public interface IActivityLogDataService
    {
        Task<IList<ActivityLog>> GetLogsAsync(string module, string action, string fromDate, string toDate, int limit);
    }

    public sealed class ActivityLogDataService : IActivityLogDataService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public ActivityLogDataService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<ActivityLog>> GetLogsAsync(string module, string action, string fromDate, string toDate, int limit)
        {
            var response = await _executor.ExecuteAuthorizedAsync<IActivityLogService, ActivityLogListResponse>(
                WcfEndpoints.ActivityLogService,
                _session.Token,
                service => service.GetActivityLogsAsync(module, action, fromDate, toDate, limit));
            return response.Logs ?? new List<ActivityLog>();
        }
    }

    public interface ISubscriptionDataService
    {
        Task<IList<Subscription>> GetSubscriptionsAsync();
        Task<SubscriptionActionResponse> UpdateSubscriptionAsync(string userId, string type);
    }

    public sealed class SubscriptionDataService : ISubscriptionDataService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public SubscriptionDataService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<Subscription>> GetSubscriptionsAsync()
        {
            var response = await _executor.ExecuteAuthorizedAsync<ISubscriptionService, SubscriptionListResponse>(
                WcfEndpoints.SubscriptionService,
                _session.Token,
                service => service.GetAllSubscriptionsAsync());
            return response.Subscriptions ?? new List<Subscription>();
        }

        public Task<SubscriptionActionResponse> UpdateSubscriptionAsync(string userId, string type)
        {
            return _executor.ExecuteAuthorizedAsync<ISubscriptionService, SubscriptionActionResponse>(
                WcfEndpoints.SubscriptionService,
                _session.Token,
                service => service.UpsertSubscriptionAsync(new UpsertSubscriptionRequest
                {
                    UserId = userId,
                    Type = type
                }));
        }
    }

    public interface IBackupDataService
    {
        Task<IList<Backup>> GetBackupsAsync();
        Task<BackupActionResponse> CreateBackupAsync();
        Task<BackupActionResponse> RestoreBackupAsync(string backupId, string mode);
        Task<BaseResponse> DeleteBackupAsync(string backupId);
    }

    public sealed class BackupDataService : IBackupDataService
    {
        private readonly IWcfClientExecutor _executor;
        private readonly IAppSession _session;

        public BackupDataService(IWcfClientExecutor executor, IAppSession session)
        {
            _executor = executor;
            _session = session;
        }

        public async Task<IList<Backup>> GetBackupsAsync()
        {
            var response = await _executor.ExecuteAuthorizedAsync<IBackupService, BackupListResponse>(
                WcfEndpoints.BackupService,
                _session.Token,
                service => service.GetDatabaseBackupsAsync());
            return response.Backups ?? new List<Backup>();
        }

        public Task<BackupActionResponse> CreateBackupAsync()
        {
            return _executor.ExecuteAuthorizedAsync<IBackupService, BackupActionResponse>(
                WcfEndpoints.BackupService,
                _session.Token,
                service => service.CreateDatabaseBackupAsync());
        }

        public Task<BackupActionResponse> RestoreBackupAsync(string backupId, string mode)
        {
            return _executor.ExecuteAuthorizedAsync<IBackupService, BackupActionResponse>(
                WcfEndpoints.BackupService,
                _session.Token,
                service => service.RestoreDatabaseBackupAsync(new RestoreBackupRequest
                {
                    BackupId = backupId,
                    Mode = string.IsNullOrWhiteSpace(mode) ? "replace" : mode
                }));
        }

        public Task<BaseResponse> DeleteBackupAsync(string backupId)
        {
            return _executor.ExecuteAuthorizedAsync<IBackupService, BaseResponse>(
                WcfEndpoints.BackupService,
                _session.Token,
                service => service.DeleteDatabaseBackupAsync(backupId));
        }
    }
}
