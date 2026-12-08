using System.Windows;
using System.Windows.Controls;
using Nexus.Net;

namespace Nexus.App.Pages;

public sealed class DashboardPage : UserControl
{
    private readonly StackPanel _root = new();
    private readonly NexusServer _server = App.Host.Server;

    public DashboardPage()
    {
        Content = _root;
        Loaded += (_, _) => { _server.StateChanged += OnChanged; Render(); };
        Unloaded += (_, _) => _server.StateChanged -= OnChanged;
    }

    private void OnChanged() => Dispatcher.BeginInvoke(Render);

    private void Render()
    {
        _root.Children.Clear();
        _root.Children.Add(Ui.Title("Dashboard"));
        var wrap = new WrapPanel();

        var connected = _server.Connected;
        wrap.Children.Add(Ui.Card("Connection", Ui.Rows(
            ("Server", _server.IsRunning ? $"Listening on port {_server.Port} (TLS)" : "Not running"),
            ("Connected devices", connected.Count == 0 ? "None" : string.Join(", ", connected.Select(c => c.Name))),
            ("Paired devices", App.Host.Devices.All.Count.ToString()),
            ("Connection type", connected.Count == 0 ? "—" : (connected[0].RemoteAddress is "127.0.0.1" or "::1" ? "USB (adb reverse)" : "Wi-Fi / LAN"))), 340));

        wrap.Children.Add(Ui.Card("This PC", Ui.Rows(
            ("Name", Environment.MachineName),
            ("OS", Environment.OSVersion.VersionString),
            ("Logical processors", Environment.ProcessorCount.ToString()),
            ("Installed RAM", $"{GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024 / 1024:F1} GB"),
            ("Live sensors (CPU/GPU/temps)", "Not available yet — Phase 3")), 340));

        wrap.Children.Add(Ui.Card("Active modules", Ui.Rows(
            ("Pairing & connection", "Active"),
            ("Keyboard / touchpad", "In development (Phase 2)"),
            ("Monitoring dashboard", "In development (Phase 3)"),
            ("Phone control", "In development (Phase 4)"),
            ("Second screen", "In development (Phase 5)"),
            ("File transfer", "In development (Phase 6)")), 340));

        if (_server.IsRunning is false && App.Host.StartupError is { } err)
            wrap.Children.Add(Ui.Card("Startup error", Ui.Text(err + "\nSee %LOCALAPPDATA%\\NexusLink\\nexus.log", 12, "Bad"), 340));

        _root.Children.Add(wrap);
    }
}
