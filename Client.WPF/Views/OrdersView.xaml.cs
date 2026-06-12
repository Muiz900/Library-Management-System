using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Client.WPF.ViewModels;

namespace Client.WPF.Views
{
    public partial class OrdersView : UserControl
    {
        private readonly DispatcherTimer _refreshTimer;

        public OrdersView()
        {
            InitializeComponent();

            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(1)
            };
            _refreshTimer.Tick += RefreshTimer_Tick;

            Loaded += OrdersView_Loaded;
            Unloaded += OrdersView_Unloaded;
        }

        private void OrdersView_Loaded(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Start();
        }

        private void OrdersView_Unloaded(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Stop();
        }

        private void RefreshTimer_Tick(object sender, EventArgs e)
        {
            var viewModel = DataContext as OrdersViewModel;
            if (viewModel == null || viewModel.IsBusy || !IsVisible)
            {
                return;
            }

            if (viewModel.RefreshCommand.CanExecute(null))
            {
                viewModel.RefreshCommand.Execute(null);
            }
        }
    }
}
