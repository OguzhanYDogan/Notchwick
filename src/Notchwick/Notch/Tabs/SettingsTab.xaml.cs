using System.Windows;
using System.Windows.Controls;

namespace Notchwick.Notch.Tabs;

public partial class SettingsTab : UserControl
{
    public SettingsTab(SettingsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        ThemeLens.Place = PlaceTheme;
        ThemeLens.Drawn += () =>
        {
            Canvas.SetLeft(ThemeRing, ThemeLens.Pill.Center.X - ThemeRing.Width / 2);
            Canvas.SetTop(ThemeRing, ThemeLens.Pill.Center.Y - ThemeRing.Height / 2);
        };
        Services.ThemeService.Changed += ThemeLens.Move;
        // The Run key can be changed elsewhere (Task Manager > Startup apps): re-read whenever the tab is shown.
        IsVisibleChanged += (_, e) => { if (e.NewValue is true) vm.Refresh(); };
    }

    private void PlaceTheme()
    {
        var themes = ((SettingsViewModel)DataContext).Themes;
        var index = themes.ToList().FindIndex(t => t.Key == Services.ThemeService.Current.Key);
        var pill = ThemeLens.Pill;
        (pill.HalfWidth, pill.HalfHeight, pill.Visible) = (ThemeRing.Width / 2, ThemeRing.Height / 2, index >= 0);
        ThemeRing.Visibility = pill.Visible ? Visibility.Visible : Visibility.Collapsed;
        if (index >= 0) pill.MoveTo((index + 0.5) * ThemeLens.ActualWidth / themes.Count, ThemeLens.ActualHeight / 2);
    }
}
