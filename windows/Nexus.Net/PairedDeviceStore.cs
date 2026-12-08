using System.Text.Json;
using Nexus.Protocol;

namespace Nexus.Net;

public sealed record PairedDevice(string DeviceId, string Name, string TokenBase64Url, DateTimeOffset PairedAt, DateTimeOffset? LastSeen);

/// <summary>JSON file in the per-user data directory. Tokens are HMAC keys, so they must be stored (not hashed).
/// The directory is per-user; see documentation/SECURITY.md for the DPAPI hardening item.</summary>
public sealed class PairedDeviceStore
{
    private readonly string _path;
    private readonly object _gate = new();
    private List<PairedDevice> _devices;

    public PairedDeviceStore(string path)
    {
        _path = path;
        _devices = Load();
    }

    public event Action? Changed;

    public IReadOnlyList<PairedDevice> All { get { lock (_gate) return _devices.ToList(); } }

    public PairedDevice? Find(string deviceId) { lock (_gate) return _devices.FirstOrDefault(d => d.DeviceId == deviceId); }

    public string Add(string deviceId, string name)
    {
        var token = PairingCrypto.RandomBase64Url(32);
        lock (_gate)
        {
            _devices.RemoveAll(d => d.DeviceId == deviceId);
            _devices.Add(new PairedDevice(deviceId, name, token, DateTimeOffset.UtcNow, null));
            Save();
        }
        Changed?.Invoke();
        return token;
    }

    public void Touch(string deviceId)
    {
        lock (_gate)
        {
            var i = _devices.FindIndex(d => d.DeviceId == deviceId);
            if (i < 0) return;
            _devices[i] = _devices[i] with { LastSeen = DateTimeOffset.UtcNow };
            Save();
        }
        Changed?.Invoke();
    }

    public void Rename(string deviceId, string name)
    {
        lock (_gate)
        {
            var i = _devices.FindIndex(d => d.DeviceId == deviceId);
            if (i < 0) return;
            _devices[i] = _devices[i] with { Name = name };
            Save();
        }
        Changed?.Invoke();
    }

    public void Forget(string deviceId)
    {
        lock (_gate) { _devices.RemoveAll(d => d.DeviceId == deviceId); Save(); }
        Changed?.Invoke();
    }

    private List<PairedDevice> Load()
    {
        try { return File.Exists(_path) ? JsonSerializer.Deserialize<List<PairedDevice>>(File.ReadAllText(_path)) ?? new() : new(); }
        catch (Exception ex) when (ex is IOException or JsonException) { return new(); }
    }

    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_devices));
        File.Move(tmp, _path, overwrite: true);
    }
}
