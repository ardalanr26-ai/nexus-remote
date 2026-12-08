using System.IO;
using System.Windows;
using Microsoft.Extensions.Logging;
using Nexus.Net;

namespace Nexus.App;

public partial class App : Application
{
    public static AppHost Host { get; private set; } = null!;
    private System.Windows.Forms.NotifyIcon? _tray;
    private MainWindow? _window;
    private Mutex? _single;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, "NexusLink.SingleInstance", out var first);
        if (!first) { Shutdown(); return; }

        Host = new AppHost();
        try { await Host.StartAsync(); }
        catch (Exception ex)
        {
            Host.Log.LogError(ex, "Server failed to start");
            Host.StartupError = ex.Message;
        }

        _window = new MainWindow();
        _tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "NEXUS LINK", Visible = true,
            ContextMenuStrip = new System.Windows.Forms.ContextMenuStrip()
        };
        _tray.ContextMenuStrip.Items.Add("Open NEXUS LINK", null, (_, _) => ShowWindow());
        _tray.ContextMenuStrip.Items.Add("Exit", null, (_, _) => ExitApp());
        _tray.DoubleClick += (_, _) => ShowWindow();

        if (!e.Args.Contains("--tray")) ShowWindow();
    }

    public void ShowWindow() { _window!.Show(); _window.WindowState = WindowState.Normal; _window.Activate(); }

    public void ExitApp()
    {
        _window!.AllowClose = true;
        _tray!.Visible = false; _tray.Dispose();
        Host.StopAsync().GetAwaiter().GetResult();
        Shutdown();
    }
}

/// <summary>Owns long-lived services: settings, device store, certificate, server, logging.</summary>
public sealed class AppHost
{
    public static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexusLink");

    public ILogger Log { get; }
    public Settings Settings { get; } = Settings.Load(Path.Combine(DataDir, "settings.json"));
    public PairedDeviceStore Devices { get; } = new(Path.Combine(DataDir, "devices.json"));
    public NexusServer Server { get; }
    public string? StartupError { get; set; }

    public AppHost()
    {
        Directory.CreateDirectory(DataDir);
        Log = LoggerFactory.Create(b => b.AddProvider(new FileLoggerProvider(Path.Combine(DataDir, "nexus.log")))).CreateLogger("Nexus");
        var cert = CertificateStore.LoadOrCreate(DataDir);
        Server = new NexusServer(cert, Devices, Log, Environment.MachineName);
    }

    public Task StartAsync() => Server.StartAsync(NexusServer.DefaultPort);
    public Task StopAsync() => Server.StopAsync();
}
