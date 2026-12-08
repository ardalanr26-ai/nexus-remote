using System.Windows;
using System.Windows.Controls;

namespace Nexus.App.Pages;

public sealed class SettingsPage : UserControl
{
    public SettingsPage()
    {
        var s = App.Host.Settings;
        var sp = new StackPanel();
        sp.Children.Add(Ui.Title("Settings"));

        CheckBox Check(string label, bool value, Action<bool> set)
        {
            var c = new CheckBox { Content = label, IsChecked = value, Foreground = Ui.B("Text"), Margin = new Thickness(0, 6, 0, 6) };
            c.Click += (_, _) => { set(c.IsChecked == true); s.Save(); };
            return c;
        }

        var body = new StackPanel();
        body.Children.Add(Check("Start NEXUS LINK with Windows (minimized to tray)", s.StartWithWindows, v => { s.StartWithWindows = v; s.ApplyAutostart(); }));
        body.Children.Add(Check("Closing the window minimizes to the system tray", s.CloseToTray, v => s.CloseToTray = v));
        body.Children.Add(Ui.Text("Port is fixed at 47800 in Phase 1. Themes, port configuration and diagnostics arrive in later phases.", 12, "TextDim"));
        sp.Children.Add(Ui.Card("General", body, 520));
        sp.Children.Add(Ui.Card("Logs", Ui.Text($"{AppHost.DataDir}\\nexus.log", 12, "TextDim"), 520));
        Content = sp;
    }
}
