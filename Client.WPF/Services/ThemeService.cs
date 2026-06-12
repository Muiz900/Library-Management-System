using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Client.WPF
{
    public interface IThemeService
    {
        bool IsDark { get; }
        void ToggleTheme();
        void CycleAccent();
    }

    public sealed class ThemeService : IThemeService
    {
        private readonly Color[] _accents =
        {
            (Color)ColorConverter.ConvertFromString("#3BF3FF"),
            (Color)ColorConverter.ConvertFromString("#53A0FF"),
            (Color)ColorConverter.ConvertFromString("#FF4CC4"),
            (Color)ColorConverter.ConvertFromString("#7DFF5D")
        };

        private int _accentIndex;

        public bool IsDark { get; private set; } = true;

        public void ToggleTheme()
        {
            IsDark = !IsDark;
            ApplyTheme();
        }

        public void CycleAccent()
        {
            _accentIndex = (_accentIndex + 1) % _accents.Length;
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            var resources = Application.Current.Resources;
            var accent = _accents[_accentIndex];

            SetBrush(resources, "AccentBrush", accent);
            SetBrush(resources, "SuccessBrush", (Color)ColorConverter.ConvertFromString("#48E1A1"));
            SetBrush(resources, "WarningBrush", (Color)ColorConverter.ConvertFromString("#FFBF48"));
            SetBrush(resources, "DangerBrush", (Color)ColorConverter.ConvertFromString("#FF6A84"));

            if (IsDark)
            {
                SetBrush(resources, "WindowBackgroundBrush", (Color)ColorConverter.ConvertFromString("#070B17"));
                SetBrush(resources, "SidebarBackgroundBrush", (Color)ColorConverter.ConvertFromString("#0D1325"));
                SetBrush(resources, "SurfaceBrush", (Color)ColorConverter.ConvertFromString("#141D33"));
                SetBrush(resources, "SurfaceAltBrush", (Color)ColorConverter.ConvertFromString("#192540"));
                SetBrush(resources, "InputBackgroundBrush", (Color)ColorConverter.ConvertFromString("#101A2D"));
                SetBrush(resources, "TextPrimaryBrush", (Color)ColorConverter.ConvertFromString("#F2F7FF"));
                SetBrush(resources, "TextSecondaryBrush", (Color)ColorConverter.ConvertFromString("#A5B8D8"));
                SetBrush(resources, "TextMutedBrush", (Color)ColorConverter.ConvertFromString("#8191AB"));
                SetBrush(resources, "BorderBrushNeon", (Color)ColorConverter.ConvertFromString("#2C4061"));
                SetBrush(resources, "HoverBrush", (Color)ColorConverter.ConvertFromString("#20304D"));
                SetBrush(resources, "AccentSoftBrush", Blend(accent, (Color)ColorConverter.ConvertFromString("#141D33"), 0.18));
            }
            else
            {
                SetBrush(resources, "WindowBackgroundBrush", (Color)ColorConverter.ConvertFromString("#EDF3FB"));
                SetBrush(resources, "SidebarBackgroundBrush", (Color)ColorConverter.ConvertFromString("#DCE6F3"));
                SetBrush(resources, "SurfaceBrush", (Color)ColorConverter.ConvertFromString("#FFFFFF"));
                SetBrush(resources, "SurfaceAltBrush", (Color)ColorConverter.ConvertFromString("#EAF0F8"));
                SetBrush(resources, "InputBackgroundBrush", (Color)ColorConverter.ConvertFromString("#F7FAFD"));
                SetBrush(resources, "TextPrimaryBrush", (Color)ColorConverter.ConvertFromString("#122034"));
                SetBrush(resources, "TextSecondaryBrush", (Color)ColorConverter.ConvertFromString("#4A5B73"));
                SetBrush(resources, "TextMutedBrush", (Color)ColorConverter.ConvertFromString("#70829A"));
                SetBrush(resources, "BorderBrushNeon", (Color)ColorConverter.ConvertFromString("#C8D5E5"));
                SetBrush(resources, "HoverBrush", (Color)ColorConverter.ConvertFromString("#DDE8F6"));
                SetBrush(resources, "AccentSoftBrush", Blend(accent, Colors.White, 0.18));
            }
        }

        private static void SetBrush(ResourceDictionary resources, string key, Color color)
        {
            resources[key] = new SolidColorBrush(color);
        }

        private static Color Blend(Color top, Color bottom, double amount)
        {
            var weight = Math.Max(0, Math.Min(1, amount));
            var inverse = 1.0 - weight;
            return Color.FromRgb(
                (byte)(top.R * weight + bottom.R * inverse),
                (byte)(top.G * weight + bottom.G * inverse),
                (byte)(top.B * weight + bottom.B * inverse));
        }
    }
}
