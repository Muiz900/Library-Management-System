using System.Windows;

namespace Client.WPF.Infrastructure.Helpers
{
    /// <summary>
    /// Carries a DataContext value into DataGrid column definitions.
    /// DataGridColumn is not part of the visual tree, so standard {Binding} and
    /// RelativeSource do not resolve there.  Declaring a BindingProxy in the
    /// UserControl.Resources and binding its Data property to the view-model lets
    /// columns reach any property through Source={StaticResource Proxy}.
    /// </summary>
    public sealed class BindingProxy : Freezable
    {
        public static readonly DependencyProperty DataProperty =
            DependencyProperty.Register(
                nameof(Data),
                typeof(object),
                typeof(BindingProxy),
                new UIPropertyMetadata(null));

        public object Data
        {
            get => GetValue(DataProperty);
            set => SetValue(DataProperty, value);
        }

        protected override Freezable CreateInstanceCore() => new BindingProxy();
    }
}
