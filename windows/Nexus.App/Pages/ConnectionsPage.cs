using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Nexus.Net;
using QRCoder;

namespace Nexus.App.Pages;

public sealed class ConnectionsPage : UserControl
{
    private readonly NexusServer _server = App.Host.Server;
    private readonly StackPanel _root = new();
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly TextBlock _expiry = Ui.Text("", 12, "TextDim");
    private string? _selectedIp;

    public ConnectionsPage()
    {
        Content = new ScrollViewer { Content = _root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _selectedIp = Ui.LocalIPv4().FirstOrDefault();
        Loaded += (_, _) => { _server.StateChanged += OnChanged; _tick.Tick += OnTick; _tick.Start(); if (_server.Pairing is null) _server.StartPairing(); else Render(); };
        Unloaded += (_, _) => { _server.StateChanged -= OnChanged; _tick.Tick -= OnTick; _tick.Stop(); };
    }

    private void OnChanged() => Dispatcher.BeginInvoke(Render);

    private void OnTick(object? s, EventArgs e)
    {
        var p = _server.Pairing;
        if (p is null) return;
        var left = p.ExpiresAt - DateTimeOffset.UtcNow;
        if (!p.IsActive) _expiry.Text = left <= TimeSpan.Zero ? "Code expired — generate a new one." : "Code locked or used — generate a new one.";
        else _expiry.Text = $"Expires in {left:m\\:ss}";
    }

    private void Render()
    {
        _root.Children.Clear();
        _root.Children.Add(Ui.Title("Connections"));
        var wrap = new WrapPanel();
        var ips = Ui.LocalIPv4();

        // ---- Wi-Fi pairing
        var wifi = new StackPanel();
        if (!_server.IsRunning)
            wifi.Children.Add(Ui.Text("Server is not running: " + (App.Host.StartupError ?? "unknown error") + "\nPort 47800 may be in use. See nexus.log.", 12, "Bad"));
        else if (ips.Count == 0)
            wifi.Children.Add(Ui.Text("No network adapter with an IPv4 address was found. Connect to Wi-Fi/Ethernet, or use USB.", 12, "Bad"));
        else
        {
            _selectedIp = ips.Contains(_selectedIp!) ? _selectedIp : ips[0];
            if (ips.Count > 1)
            {
                var combo = new ComboBox { ItemsSource = ips, SelectedItem = _selectedIp, Width = 200, Margin = new Thickness(0, 0, 0, 10), HorizontalAlignment = HorizontalAlignment.Left };
                combo.SelectionChanged += (_, _) => { if (combo.SelectedItem is string ip && ip != _selectedIp) { _selectedIp = ip; Render(); } };
                wifi.Children.Add(Ui.Text("Network adapter (pick the one your phone is on):", 12, "TextDim"));
                wifi.Children.Add(combo);
            }
            var session = _server.Pairing;
            if (session is not null && session.IsActive)
            {
                var uri = session.BuildUri(_selectedIp!, _server.Port, _server.Fingerprint, _server.ServerName);
                wifi.Children.Add(new Image { Source = Qr(uri), Width = 220, Height = 220, HorizontalAlignment = HorizontalAlignment.Left, SnapsToDevicePixels = true });
                wifi.Children.Add(Ui.Text($"PIN: {session.Pin}", 28, "Accent", FontWeights.Bold, true));
                wifi.Children.Add(Ui.Text($"Address: {_selectedIp}:{_server.Port}", 12, "TextDim"));
            }
            wifi.Children.Add(_expiry); OnTick(null, EventArgs.Empty);
            var gen = new Button { Content = "Generate new pairing code", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            gen.Click += (_, _) => _server.StartPairing();
            wifi.Children.Add(gen);
        }
        wrap.Children.Add(Ui.Card("Wi-Fi pairing", wifi, 340));

        // ---- Help
        wrap.Children.Add(Ui.Card("How to connect", Ui.Text(
            "Wi-Fi\n1. Put the phone and this PC on the same network.\n2. In the Android app, open Connection and scan this QR code (or enter this PC's address and the PIN).\n3. If it cannot connect, allow NEXUS LINK through Windows Firewall (TCP 47800). See the README.\n\n" +
            "USB\n1. On the phone: Settings → About phone → tap Build number 7 times → Developer options → enable USB debugging.\n2. Plug in the USB cable and accept the prompt on the phone.\n3. Run:  adb reverse tcp:47800 tcp:47800\n4. In the Android app choose USB and enter the PIN.\n\n" +
            "Bluetooth: not implemented yet (planned for discovery and low-bandwidth commands only).", 12), 420));

        // ---- Live state
        var conn = _server.Connected;
        wrap.Children.Add(Ui.Card("Connection state", Ui.Rows(
            ("Server", _server.IsRunning ? "Running" : "Stopped"),
            ("Certificate fingerprint", _server.Fingerprint[..16] + "…"),
            ("Active sessions", conn.Count == 0 ? "None" : string.Join("\n", conn.Select(c => $"{c.Name} · {c.RemoteAddress} · since {c.ConnectedAt.LocalDateTime:T}"))),
            ("Latency", "Shown on the phone (client-measured RTT)")), 420));
        _root.Children.Add(wrap);
    }

    private static BitmapImage Qr(string content)
    {
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(10);
        var bmp = new BitmapImage();
        bmp.BeginInit(); bmp.StreamSource = new MemoryStream(png); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit(); bmp.Freeze();
        return bmp;
    }
}
