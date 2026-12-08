using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace Nexus.App;

public sealed class Settings
{
    public bool StartWithWindows { get; set; }
    public bool CloseToTray { get; set; } = true;
    private string _path = "";

    public static Settings Load(string path)
    {
        try { var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new(); s._path = path; return s; }
        catch (Exception ex) when (ex is IOException or JsonException) { return new Settings { _path = path }; }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(this));
    }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public void ApplyAutostart()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key is null) return;
        if (StartWithWindows) key.SetValue("NexusLink", $"\"{Environment.ProcessPath}\" --tray");
        else key.DeleteValue("NexusLink", throwOnMissingValue: false);
    }
}

public sealed class FileLoggerProvider(string path) : ILoggerProvider
{
    private readonly object _gate = new();
    public ILogger CreateLogger(string categoryName) => new FileLogger(path, _gate);
    public void Dispose() { }

    private sealed class FileLogger(string path, object gate) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> fmt)
        {
            if (!IsEnabled(level)) return;
            lock (gate)
            {
                try
                {
                    if (File.Exists(path) && new FileInfo(path).Length > 2_000_000) File.Move(path, path + ".old", true);
                    File.AppendAllText(path, $"{DateTime.Now:s} [{level}] {fmt(state, ex)}{(ex is null ? "" : "\n" + ex)}\n");
                }
                catch (IOException) { }
            }
        }
    }
}
