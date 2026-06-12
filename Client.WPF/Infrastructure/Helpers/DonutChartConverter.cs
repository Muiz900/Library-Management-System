using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Data;
using System.Windows.Media;
using Client.WPF.Models;

namespace Client.WPF.Infrastructure.Helpers
{
    /// <summary>
    /// Represents a single arc segment of a donut chart,
    /// with a pre-computed WPF Brush so no XAML converter is required.
    /// </summary>
    public class DonutSegment
    {
        public string   Label      { get; set; }
        public double   Value      { get; set; }
        public double   Percentage { get; set; }
        public string   PathData   { get; set; }
        /// <summary>WPF SolidColorBrush — bind directly to Stroke/Fill.</summary>
        public SolidColorBrush Brush { get; set; }
        /// <summary>Hex string retained for legend dot Fill via SolidColorBrush.</summary>
        public string   ColorHex   { get; set; }
    }

    /// <summary>
    /// Converts ObservableCollection&lt;DashboardBar&gt; → List&lt;DonutSegment&gt;.
    /// ConverterParameter: "skip,take"  (e.g. "0,4" or "4,4")
    /// </summary>
    public class DonutChartConverter : IValueConverter
    {
        // ── colour palette ────────────────────────────────────────────────
        private static readonly Color[] ColourPalette =
        {
            Color.FromRgb(0x3B, 0xF3, 0xFF), // Neon Cyan
            Color.FromRgb(0xA8, 0x55, 0xF7), // Neon Purple
            Color.FromRgb(0xEC, 0x48, 0x99), // Neon Pink
            Color.FromRgb(0xF5, 0x9E, 0x0B), // Amber
            Color.FromRgb(0x10, 0xB9, 0x81), // Emerald
            Color.FromRgb(0x3B, 0x82, 0xF6), // Blue
            Color.FromRgb(0x63, 0x66, 0xF1), // Indigo
            Color.FromRgb(0xEF, 0x44, 0x44), // Red
        };

        // ── canvas geometry constants (100×100 viewport) ──────────────────
        private const double Cx = 50.0;
        private const double Cy = 50.0;
        private const double R  = 35.0;

        // ─────────────────────────────────────────────────────────────────
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is IEnumerable<DashboardBar> bars))
                return null;

            var list = bars.ToList();

            // Apply optional skip/take range from ConverterParameter
            if (parameter is string rangeStr && !string.IsNullOrWhiteSpace(rangeStr))
            {
                var parts = rangeStr.Split(',');
                if (parts.Length == 2 &&
                    int.TryParse(parts[0], out int skip) &&
                    int.TryParse(parts[1], out int take))
                {
                    list = list.Skip(skip).Take(take).ToList();
                }
            }

            if (list.Count == 0)
                return null;

            double total = list.Sum(b => b.Value);

            // ── empty / all-zero state: one neutral ring ──────────────────
            if (total <= 0)
            {
                var noDataBrush = new SolidColorBrush(Color.FromArgb(0x44, 0x3B, 0xF3, 0xFF));
                noDataBrush.Freeze();

                // Full circle (359.99°)
                string fullArc = BuildArcPath(0, 359.99);

                return new List<DonutSegment>
                {
                    new DonutSegment
                    {
                        Label    = "No Data",
                        Value    = 0,
                        Percentage = 0,
                        PathData = fullArc,
                        Brush    = noDataBrush,
                        ColorHex = "#3BF3FF"
                    }
                };
            }

            // ── normal segments ───────────────────────────────────────────
            var segments    = new List<DonutSegment>();
            double startDeg = 0.0;
            int    colorIdx = 0;

            foreach (var bar in list)
            {
                if (bar.Value <= 0) continue;

                double sweep  = (bar.Value / total) * 360.0;
                // Clamp to prevent degenerate full-circle arc command
                if (sweep >= 360.0) sweep = 359.99;

                string pathData = BuildArcPath(startDeg, sweep);

                var color  = ColourPalette[colorIdx % ColourPalette.Length];
                var brush  = new SolidColorBrush(color);
                brush.Freeze();

                segments.Add(new DonutSegment
                {
                    Label      = bar.Label,
                    Value      = bar.Value,
                    Percentage = (bar.Value / total) * 100.0,
                    PathData   = pathData,
                    Brush      = brush,
                    ColorHex   = $"#{color.R:X2}{color.G:X2}{color.B:X2}"
                });

                startDeg += sweep;
                colorIdx++;
            }

            return segments;
        }

        // ─────────────────────────────────────────────────────────────────
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();

        // ── helpers ───────────────────────────────────────────────────────
        /// <summary>
        /// Builds an SVG arc path command for the donut ring.
        /// Angles are measured clockwise from 12-o'clock (−90° offset).
        /// </summary>
        private static string BuildArcPath(double startDeg, double sweepDeg)
        {
            double startRad = (startDeg - 90.0) * Math.PI / 180.0;
            double endRad   = (startDeg + sweepDeg - 90.0) * Math.PI / 180.0;

            double x1 = Cx + R * Math.Cos(startRad);
            double y1 = Cy + R * Math.Sin(startRad);
            double x2 = Cx + R * Math.Cos(endRad);
            double y2 = Cy + R * Math.Sin(endRad);

            string largeArc = sweepDeg > 180.0 ? "1" : "0";

            return string.Format(CultureInfo.InvariantCulture,
                "M {0:0.###},{1:0.###} A {2:0.###},{2:0.###} 0 {3} 1 {4:0.###},{5:0.###}",
                x1, y1, R, largeArc, x2, y2);
        }
    }
}
