using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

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
        IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is true) vm.Refresh();
            else vm.IsVersionOpen = false; // the next visit begins at the front
        };
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(SettingsViewModel.IsVersionOpen)) Turn(vm.IsVersionOpen); };
    }

    /// <summary>The version page comes in from the right while the general settings leave to the left, and back.</summary>
    private void Turn(bool toVersion)
    {
        Slide(General, !toVersion, -28);
        Slide(VersionPage, toVersion, 28);

        void Slide(FrameworkElement page, bool shown, double side)
        {
            page.IsHitTestVisible = shown;
            page.BeginAnimation(OpacityProperty, null);
            if (!IsVisible || !SystemParameters.ClientAreaAnimation)
            {
                page.RenderTransform = Transform.Identity;
                page.Visibility = shown ? Visibility.Visible : Visibility.Hidden;
                return;
            }
            page.Visibility = Visibility.Visible;
            var move = new TranslateTransform();
            page.RenderTransform = move;
            var time = TimeSpan.FromMilliseconds(shown ? 260 : 160);
            move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(shown ? side : 0, shown ? 0 : side, time)
            { EasingFunction = new CubicEase { EasingMode = shown ? EasingMode.EaseOut : EasingMode.EaseIn } });
            var fade = new DoubleAnimation(shown ? 0 : 1, shown ? 1 : 0, time);
            fade.Completed += (_, _) => { if (((SettingsViewModel)DataContext).IsVersionOpen == toVersion && !shown) page.Visibility = Visibility.Hidden; };
            page.BeginAnimation(OpacityProperty, fade);
        }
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
