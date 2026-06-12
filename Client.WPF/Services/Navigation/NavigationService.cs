using System;
using System.Threading.Tasks;
using Client.WPF.Infrastructure;
using Client.WPF.ViewModels;

namespace Client.WPF.Services.Navigation
{
    public interface INavigationService
    {
        BaseViewModel CurrentViewModel { get; }
        string CurrentRoute { get; }
        event EventHandler Navigated;
        void Configure(Func<string, Task<BaseViewModel>> factory);
        Task NavigateAsync(string route);
    }

    public sealed class NavigationService : INavigationService
    {
        private Func<string, Task<BaseViewModel>> _factory;

        public BaseViewModel CurrentViewModel { get; private set; }

        public string CurrentRoute { get; private set; }

        public event EventHandler Navigated;

        public void Configure(Func<string, Task<BaseViewModel>> factory)
        {
            _factory = factory;
        }

        public async Task NavigateAsync(string route)
        {
            if (_factory == null)
            {
                throw new InvalidOperationException("Navigation factory has not been configured.");
            }

            CurrentRoute = route;
            CurrentViewModel = await _factory(route);
            Navigated?.Invoke(this, EventArgs.Empty);
        }
    }
}
