using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Client.WPF.Infrastructure.Helpers
{
    /// <summary>
    /// Converts a boolean to a DataGridLength so that DataGrid columns can be shown or
    /// hidden via a ViewModel binding.  
    ///   true  → the column is visible (uses the ConverterParameter as the width string,
    ///            or "Auto" when no parameter is supplied).
    ///   false → the column is collapsed (Width = 0, MinWidth = 0).
    ///
    /// Usage in XAML (bind Width and MinWidth together):
    ///   Width="{Binding IsStaff,
    ///       Converter={StaticResource BoolToGridWidth},
    ///       ConverterParameter=150}"
    /// </summary>
    public sealed class BooleanToDataGridLengthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var show = value is bool flag && flag;

            if (!show)
            {
                return new DataGridLength(0);
            }

            // ConverterParameter can be a plain number ("150"), a star value ("1.5*"),
            // or "Auto".  Fall back to Auto when nothing is supplied.
            var param = parameter as string;
            if (string.IsNullOrWhiteSpace(param))
            {
                return DataGridLength.Auto;
            }

            if (param.EndsWith("*", StringComparison.Ordinal))
            {
                if (double.TryParse(
                        param.TrimEnd('*'),
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out var stars))
                {
                    return new DataGridLength(stars, DataGridLengthUnitType.Star);
                }
                return new DataGridLength(1, DataGridLengthUnitType.Star);
            }

            if (double.TryParse(param, NumberStyles.Any, CultureInfo.InvariantCulture, out var px))
            {
                return new DataGridLength(px);
            }

            return DataGridLength.Auto;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
