using System;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows;

namespace Client.WPF.Infrastructure
{
    public class AsyncRelayCommand : ICommand
    {
        private readonly Func<object, Task> _execute;
        private readonly Predicate<object> _canExecute;
        private bool _isExecuting;

        public AsyncRelayCommand(Func<Task> execute, Func<bool> canExecute = null)
            : this(_ => execute(), canExecute == null ? (Predicate<object>)null : _ => canExecute())
        {
        }

        public AsyncRelayCommand(Func<object, Task> execute, Predicate<object> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        // Hook into CommandManager so WPF re-evaluates CanExecute whenever the
        // UI triggers a requery (e.g. after DataGrid rows are loaded, focus changes).
        // Without this, parameterised buttons inside DataGrid rows stay permanently
        // disabled even when CanToggleStatus / CanDelete are true.
        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object parameter)
        {
            return !_isExecuting && (_canExecute == null || _canExecute(parameter));
        }

        public async void Execute(object parameter)
        {
            if (!CanExecute(parameter))
            {
                return;
            }

            _isExecuting = true;
            RaiseCanExecuteChanged();

            try
            {
                await _execute(parameter);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    GetErrorMessage(ex),
                    "Action failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _isExecuting = false;
                RaiseCanExecuteChanged();
            }
        }

        public void RaiseCanExecuteChanged()
        {
            CommandManager.InvalidateRequerySuggested();
        }

        private static string GetErrorMessage(Exception ex)
        {
            var baseException = ex != null ? ex.GetBaseException() : null;
            if (baseException != null && !string.IsNullOrWhiteSpace(baseException.Message))
            {
                return baseException.Message;
            }

            return "An unexpected error interrupted the requested action.";
        }
    }
}
