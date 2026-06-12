using System;
using System.Text.RegularExpressions;
using Client.WPF.Infrastructure;
using Client.WPF.Services.Notifications;
using Client.WPF.Services.Wcf;
using Server.DTOs;

namespace Client.WPF.ViewModels
{
    public sealed class LoginViewModel : BaseViewModel
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly INotificationService _notifications;
        private string _email;
        private string _password;

        public LoginViewModel(IAuthenticationService authenticationService, INotificationService notifications)
        {
            _authenticationService = authenticationService;
            _notifications = notifications;

            DisplayName = "Sign In";
            Subtitle = "Authenticate against the existing WCF SOAP services through a modern MVVM client.";

            SignInCommand = new AsyncRelayCommand(SignInAsync, () => !IsBusy);
        }

        public event Action<LoginResponse> Authenticated;

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public AsyncRelayCommand SignInCommand { get; }

        private async System.Threading.Tasks.Task SignInAsync()
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                StatusMessage = "Enter both email address and password.";
                return;
            }

            if (!Regex.IsMatch(Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                StatusMessage = "Enter a valid email address.";
                return;
            }

            if (Password.Length < 8)
            {
                StatusMessage = "Password must be at least 8 characters long.";
                return;
            }

            IsBusy = true;
            StatusMessage = "Authorizing through the SOAP gateway...";

            try
            {
                var response = await _authenticationService.LoginAsync(Email.Trim(), Password);
                if (!response.Success)
                {
                    StatusMessage = response.Message;
                    _notifications.ShowError("Authentication failed", response.Message);
                    return;
                }

                StatusMessage = "Authentication successful.";
                _notifications.ShowSuccess("Access granted", "Opening the WPF command center.");
                Authenticated?.Invoke(response);
            }
            catch (Exception ex)
            {
                StatusMessage = "Sign-in failed: " + ex.Message;
                _notifications.ShowError("Service error", ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
