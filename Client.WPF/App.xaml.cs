using System;
using System.Threading.Tasks;
using System.Windows;
using Client.WPF.Infrastructure;
using Client.WPF.Services.Notifications;
using Client.WPF.ViewModels;

namespace Client.WPF
{
    public partial class App : Application
    {
        private ServiceLocator _services;

        protected override async void OnStartup(StartupEventArgs e)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            base.OnStartup(e);

            _services = DependencyInjection.Configure();
            var splash = new SplashScreenWindow();
            splash.Show();
            await Task.Delay(1500);
            splash.Close();

            var mainWindow = new MainWindow
            {
                DataContext = _services.Resolve<MainViewModel>()
            };

            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow = mainWindow;
            mainWindow.Show();

            var notifications = _services.Resolve<INotificationService>();
            notifications.ShowSuccess("WPF shell ready", "SOAP-compatible WCF desktop experience initialized.");
        }
    }
}
