using System;
using System.Collections.Generic;

namespace Client.WPF.Infrastructure
{
    public sealed class ServiceLocator
    {
        private readonly Dictionary<Type, Func<object>> _registrations = new Dictionary<Type, Func<object>>();

        public void RegisterSingleton<TService>(TService instance)
        {
            _registrations[typeof(TService)] = () => instance;
        }

        public void RegisterFactory<TService>(Func<TService> factory)
        {
            _registrations[typeof(TService)] = () => factory();
        }

        public TService Resolve<TService>()
        {
            if (_registrations.TryGetValue(typeof(TService), out var factory))
            {
                return (TService)factory();
            }

            throw new InvalidOperationException("Service not registered: " + typeof(TService).FullName);
        }
    }
}
