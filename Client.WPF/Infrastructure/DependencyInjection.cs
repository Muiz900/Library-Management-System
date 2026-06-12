using Client.WPF.Services.Dialogs;
using Client.WPF.Services.Navigation;
using Client.WPF.Services.Notifications;
using Client.WPF.Services.Wcf;
using Client.WPF.ViewModels;

namespace Client.WPF.Infrastructure
{
    public static class DependencyInjection
    {
        public static ServiceLocator Configure()
        {
            var services = new ServiceLocator();

            services.RegisterSingleton<IAppSession>(new AppSession());
            services.RegisterSingleton<INotificationService>(new NotificationService());
            services.RegisterSingleton<IDialogService>(new DialogService());
            services.RegisterSingleton<IThemeService>(new ThemeService());
            services.RegisterSingleton<IWcfClientExecutor>(new WcfClientExecutor());
            services.RegisterSingleton<IAuthenticationService>(new AuthenticationService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IUserDirectoryService>(new UserDirectoryService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IBookCatalogService>(new BookCatalogService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IOrderDataService>(new OrderDataService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IBorrowDataService>(new BorrowDataService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IReservationDataService>(new ReservationDataService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IFineDataService>(new FineDataService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IActivityLogDataService>(new ActivityLogDataService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<ISubscriptionDataService>(new SubscriptionDataService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<IBackupDataService>(new BackupDataService(services.Resolve<IWcfClientExecutor>(), services.Resolve<IAppSession>()));
            services.RegisterSingleton<INavigationService>(new NavigationService());

            services.RegisterSingleton(new MainViewModel(
                services,
                services.Resolve<IAppSession>(),
                services.Resolve<INavigationService>(),
                services.Resolve<INotificationService>(),
                services.Resolve<IThemeService>(),
                services.Resolve<IDialogService>()));

            return services;
        }
    }
}
