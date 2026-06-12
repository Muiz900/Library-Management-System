using Client.WPF.Infrastructure;

namespace Client.WPF.Models
{
    public sealed class DashboardMetricCard : ObservableObject
    {
        private string _title;
        private string _value;
        private string _caption;

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        public string Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }

        public string Caption
        {
            get => _caption;
            set => SetProperty(ref _caption, value);
        }
    }

    public sealed class DashboardBar : ObservableObject
    {
        private string _label;
        private double _value;
        private double _maximum = 1;

        public string Label
        {
            get => _label;
            set => SetProperty(ref _label, value);
        }

        public double Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }

        public double Maximum
        {
            get => _maximum;
            set => SetProperty(ref _maximum, value);
        }
    }
}
