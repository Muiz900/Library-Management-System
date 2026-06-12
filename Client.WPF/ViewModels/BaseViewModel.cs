using System.Threading.Tasks;
using Client.WPF.Infrastructure;

namespace Client.WPF.ViewModels
{
    public abstract class BaseViewModel : ObservableObject
    {
        private string _displayName;
        private string _subtitle;
        private bool _isBusy;
        private string _statusMessage;

        public string DisplayName
        {
            get => _displayName;
            protected set => SetProperty(ref _displayName, value);
        }

        public string Subtitle
        {
            get => _subtitle;
            protected set => SetProperty(ref _subtitle, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public virtual Task LoadAsync()
        {
            return Task.CompletedTask;
        }
    }
}
