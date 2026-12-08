using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace Nexus.App;

public partial class MainWindow : Window
{
    public bool AllowClose { get; set; }

    private static readonly (string Name, Func<UIElement> Make)[] Pages =
    {
        ("Dashboard",        () => new Pages.DashboardPage()),
        ("Phone Control",    () => new Pages.PlaceholderPage("Phone Control", "Phase 4", "Screen mirroring and input control via ADB / scrcpy protocol.")),
        ("Second Screen",    () => new Pages.PlaceholderPage("Second Screen", "Phase 5", "Requires a signed IddCx virtual display driver. See drivers/README.md.")),
        ("File Manager",     () => new Pages.PlaceholderPage("File Manager", "Phase 6", "Browse and transfer files between PC and Android.")),
        ("Keyboard & Mouse", () => new Pages.PlaceholderPage("Keyboard & Mouse", "Phase 2", "Receives keyboard and touchpad input from the phone via SendInput.")),
        ("Device Manager",   () => new Pages.DevicesPage()),
        ("Connections",      () => new Pages.ConnectionsPage()),
        ("Settings",         () => new Pages.SettingsPage()),
    };

    public MainWindow()
    {
        InitializeComponent();
        foreach (var p in Pages) Nav.Items.Add(p.Name);
        Nav.SelectedIndex = 0;
    }

    private void OnNavChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedIndex >= 0) Host.Content = Pages[Nav.SelectedIndex].Make();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose && App.Host.Settings.CloseToTray) { e.Cancel = true; Hide(); return; }
        if (!AllowClose) { e.Cancel = true; ((App)Application.Current).ExitApp(); return; }
        base.OnClosing(e);
    }
}
