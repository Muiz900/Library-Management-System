using System;
using System.Configuration;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Threading.Tasks;

namespace Client.WPF.Services.Wcf
{
    public interface IWcfClientExecutor
    {
        Task<TResult> ExecuteAsync<TContract, TResult>(string endpoint, Func<TContract, Task<TResult>> operation)
            where TContract : class;

        Task<TResult> ExecuteAuthorizedAsync<TContract, TResult>(string endpoint, string token, Func<TContract, Task<TResult>> operation)
            where TContract : class;
    }

    public static class WcfEndpoints
    {
        public static string AuthService => GetSetting("AuthServiceUrl", "http://localhost:53251/Service%20Files/AuthService.svc");
        public static string UserService => GetSetting("UserServiceUrl", "http://localhost:53251/Service%20Files/UserService.svc");
        public static string BookService => GetSetting("BookServiceUrl", "http://localhost:53251/Service%20Files/BookService.svc");
        public static string BorrowService => GetSetting("BorrowServiceUrl", "http://localhost:53251/Service%20Files/BorrowService.svc");
        public static string ReservationService => GetSetting("ReservationServiceUrl", "http://localhost:53251/Service%20Files/ReservationService.svc");
        public static string FineService => GetSetting("FineServiceUrl", "http://localhost:53251/Service%20Files/FineService.svc");
        public static string OrderService => GetSetting("OrderServiceUrl", "http://localhost:53251/Service%20Files/OrderService.svc");
        public static string ActivityLogService => GetSetting("ActivityLogServiceUrl", "http://localhost:53251/Service%20Files/ActivityLogService.svc");
        public static string SubscriptionService => GetSetting("SubscriptionServiceUrl", "http://localhost:53251/Service%20Files/SubscriptionService.svc");
        public static string BackupService => GetSetting("BackupServiceUrl", "http://localhost:53251/Service%20Files/BackupService.svc");

        private static string GetSetting(string key, string fallback)
        {
            var configuredValue = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(configuredValue) ? fallback : configuredValue;
        }
    }

    public sealed class WcfClientExecutor : IWcfClientExecutor
    {
        public Task<TResult> ExecuteAsync<TContract, TResult>(string endpoint, Func<TContract, Task<TResult>> operation)
            where TContract : class
        {
            return ExecuteWithRetryAsync(() => ExecuteInternalAsync(endpoint, null, operation));
        }

        public Task<TResult> ExecuteAuthorizedAsync<TContract, TResult>(string endpoint, string token, Func<TContract, Task<TResult>> operation)
            where TContract : class
        {
            return ExecuteWithRetryAsync(() => ExecuteInternalAsync(endpoint, token, operation));
        }

        private static async Task<TResult> ExecuteInternalAsync<TContract, TResult>(string endpoint, string token, Func<TContract, Task<TResult>> operation)
            where TContract : class
        {
            var factory = new ChannelFactory<TContract>(CreateBinding(), new EndpointAddress(endpoint));
            var proxy = factory.CreateChannel();

            try
            {
                if (string.IsNullOrWhiteSpace(token))
                {
                    return await operation(proxy);
                }

                using (new OperationContextScope((IContextChannel)proxy))
                {
                    var header = new MessageHeader<string>(token);
                    OperationContext.Current.OutgoingMessageHeaders.Add(header.GetUntypedHeader("Authorization", "ns"));
                    return await operation(proxy);
                }
            }
            finally
            {
                SafeClose(proxy);
                SafeClose(factory);
            }
        }

        private static BasicHttpBinding CreateBinding()
        {
            return new BasicHttpBinding
            {
                MaxReceivedMessageSize = 8 * 1024 * 1024,
                OpenTimeout = TimeSpan.FromSeconds(20),
                CloseTimeout = TimeSpan.FromSeconds(20),
                SendTimeout = TimeSpan.FromSeconds(40),
                ReceiveTimeout = TimeSpan.FromMinutes(5),
                ReaderQuotas =
                {
                    MaxDepth = 64,
                    MaxStringContentLength = 8 * 1024 * 1024,
                    MaxArrayLength = 8 * 1024 * 1024,
                    MaxBytesPerRead = 4096,
                    MaxNameTableCharCount = 16384
                }
            };
        }

        private static async Task<TResult> ExecuteWithRetryAsync<TResult>(Func<Task<TResult>> operation)
        {
            var attempts = 0;
            while (true)
            {
                attempts++;
                try
                {
                    return await operation();
                }
                catch (Exception ex) when ((ex is TimeoutException || ex is CommunicationException) && attempts < 2)
                {
                    await Task.Delay(400);
                }
            }
        }

        private static void SafeClose(object channelInstance)
        {
            try
            {
                var communicationObject = channelInstance as ICommunicationObject;
                if (communicationObject == null)
                {
                    return;
                }

                if (communicationObject.State == CommunicationState.Faulted)
                {
                    communicationObject.Abort();
                }
                else
                {
                    communicationObject.Close();
                }
            }
            catch
            {
                var communicationObject = channelInstance as ICommunicationObject;
                communicationObject?.Abort();
            }
        }
    }
}
