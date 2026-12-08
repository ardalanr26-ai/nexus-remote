using System.Windows;
using System.Windows.Controls;
using Nexus.Net;

namespace Nexus.App.Pages;

public sealed class DevicesPage : UserControl
{
    private readonly StackPanel _root = new();
    private readonly PairedDeviceStore _store = App.Host.Devices;
    private readonly NexusServer _server = App.Host.Server;

    public DevicesPage()
    {
        Content = _root;
        Loaded += (_, _) => { _store.Changed += OnChanged; _server.StateChanged += OnChanged; Render(); };
        Unloaded += (_, _) => { _store.Changed -= OnChanged; _server.StateChanged -= OnChanged; };
    }

    private void OnChanged() => Dispatcher.BeginInvoke(Render);

    private void Render()
    {
        _root.Children.Clear();
        _root.Children.Add(Ui.Title("Device Manager"));
        var devices = _store.All;
        if (devices.Count == 0)
        {
            _root.Children.Add(Ui.Card("No paired devices", Ui.Text("Open Connections and pair your Android device.", 13, "TextDim"), 420));
            return;
        }
        foreach (var d in devices)
        {
            var online = _server.Connected.FirstOrDefault(c => c.DeviceId == d.DeviceId);
            var name = new TextBox { Text = d.Name, Width = 220, Background = Ui.B("PanelHi"), Foreground = Ui.B("Text"), BorderBrush = Ui.B("Border"), Padding = new Thickness(6) };
            var rename = new Button { Content = "Rename", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(8, 0, 0, 0) };
            rename.Click += (_, _) => { if (!string.IsNullOrWhiteSpace(name.Text)) _store.Rename(d.DeviceId, name.Text.Trim()); };
            var forget = new Button { Content = "Forget", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(8, 0, 0, 0) };
            forget.Click += (_, _) =>
            {
                if (MessageBox.Show($"Forget '{d.Name}'? It will need to pair again.", "NEXUS LINK", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    _store.Forget(d.DeviceId);
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            row.Children.Add(name); row.Children.Add(rename); row.Children.Add(forget);

            var body = new StackPanel();
            body.Children.Add(Ui.Rows(
                ("Status", online is null ? "Offline" : $"Connected ({online.RemoteAddress})"),
                ("Paired", d.PairedAt.LocalDateTime.ToString("g")),
                ("Last connection", d.LastSeen?.LocalDateTime.ToString("g") ?? "Never"),
                ("Model / Android version", "Reported by device in a later phase"),
                ("Battery / resolution", "Reported by device in a later phase")));
            body.Children.Add(row);
            _root.Children.Add(Ui.Card(d.Name, body, 520));
        }
    }
}
