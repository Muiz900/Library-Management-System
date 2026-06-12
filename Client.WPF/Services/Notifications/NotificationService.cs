using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using Client.WPF.Models;

namespace Client.WPF.Services.Notifications
{
    public interface INotificationService
    {
        ObservableCollection<ToastNotification> Notifications { get; }
        void ShowInfo(string title, string message);
        void ShowSuccess(string title, string message);
        void ShowWarning(string title, string message);
        void ShowError(string title, string message);
    }

    public sealed class NotificationService : INotificationService
    {
        public ObservableCollection<ToastNotification> Notifications { get; } = new ObservableCollection<ToastNotification>();

        public void ShowInfo(string title, string message)
        {
            Enqueue("Info", title, message);
        }

        public void ShowSuccess(string title, string message)
        {
            Enqueue("Success", title, message);
        }

        public void ShowWarning(string title, string message)
        {
            Enqueue("Warning", title, message);
        }

        public void ShowError(string title, string message)
        {
            Enqueue("Error", title, message);
        }

        private async void Enqueue(string kind, string title, string message)
        {
            var toast = new ToastNotification
            {
                Kind = kind,
                Title = title,
                Message = message
            };

            Application.Current.Dispatcher.Invoke(() => Notifications.Add(toast));
            await Task.Delay(4200);
            Application.Current.Dispatcher.Invoke(() => Notifications.Remove(toast));
        }
    }
}
