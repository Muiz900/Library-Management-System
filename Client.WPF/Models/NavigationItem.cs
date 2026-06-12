using Client.WPF.Infrastructure;

namespace Client.WPF.Models
{
    public sealed class NavigationItem : ObservableObject
    {
        private bool _isSelected;

        public string Route { get; set; }

        public string Label { get; set; }

        public string Glyph { get; set; }

        public string Subtitle { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }
}
