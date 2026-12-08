using System;
using System.Windows;
using System.Windows.Media;

namespace EducationalTaskGenerator.UI
{
    public class AppearanceManager
    {
        private const double DefaultFontSize = 14;
        private const double MinFontSize = 12;
        private const double MaxFontSize = 20;
        private const double FontStep = 2;

        private readonly Window _window;
        private readonly ResourceDictionary _resources;
        private bool _isDarkTheme;

        public AppearanceManager(Window window, ResourceDictionary resources)
        {
            _window = window ?? throw new ArgumentNullException(nameof(window));
            _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        }

        public string ToggleTheme()
        {
            _isDarkTheme = !_isDarkTheme;

            if (_isDarkTheme)
            {
                ApplyDarkPalette();
                return "Тёмная";
            }

            ApplyLightPalette();
            return "Светлая";
        }

        public void DecreaseFont()
        {
            UpdateFontSize(Math.Max(MinFontSize, _window.FontSize - FontStep));
        }

        public void ResetFont()
        {
            UpdateFontSize(DefaultFontSize);
        }

        public void IncreaseFont()
        {
            UpdateFontSize(Math.Min(MaxFontSize, _window.FontSize + FontStep));
        }

        private void UpdateFontSize(double baseSize)
        {
            _window.FontSize = baseSize;
            double delta = baseSize - DefaultFontSize;

            _resources["BaseFontSize"] = 14 + delta;
            _resources["SubheaderFontSize"] = 15 + delta;
            _resources["SectionFontSize"] = 18 + delta;
            _resources["TitleFontSize"] = 28 + delta;
        }

        private void ApplyDarkPalette()
        {
            _resources["BgColor"] = CreateBrush("#181A20");
            _resources["CardBgColor"] = CreateBrush("#22252E");
            _resources["PrimaryColor"] = CreateBrush("#6C84E8");
            _resources["SidebarBgColor"] = CreateBrush("#1E2028");
            _resources["ActiveItemColor"] = CreateBrush("#2C3142");
            _resources["TextColor"] = CreateBrush("#F2F4F8");
            _resources["TextMutedColor"] = CreateBrush("#9AA3B8");
            _resources["BorderColor"] = CreateBrush("#323644");
        }

        private void ApplyLightPalette()
        {
            _resources["BgColor"] = CreateBrush("#F2F5FA");
            _resources["CardBgColor"] = CreateBrush("#FFFFFF");
            _resources["PrimaryColor"] = CreateBrush("#5A72D8");
            _resources["SidebarBgColor"] = CreateBrush("#EDF1F8");
            _resources["ActiveItemColor"] = CreateBrush("#DFE7F8");
            _resources["TextColor"] = CreateBrush("#1C1E23");
            _resources["TextMutedColor"] = CreateBrush("#7A8499");
            _resources["BorderColor"] = CreateBrush("#D0D5E0");
        }

        private SolidColorBrush CreateBrush(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
    }
}