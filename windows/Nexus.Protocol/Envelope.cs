using System.Text.Json;
using System.Text.Json.Nodes;

namespace Nexus.Protocol;

public static class MessageTypes
{
    public const string Challenge = "challenge";
    public const string PairRequest = "pair_request";
    public const string PairOk = "pair_ok";
    public const string Auth = "auth";
    public const string AuthOk = "auth_ok";
    public const string Ping = "ping";
    public const string Pong = "pong";
    public const string Bye = "bye";
    public const string Error = "error";
}

/// <summary>One JSON envelope per WebSocket text frame. See protocol/PROTOCOL.md.</summary>
public sealed record Envelope(string Type, JsonObject Payload, int Version = Envelope.CurrentVersion)
{
    public const int CurrentVersion = 1;
    public const int MaxFrameBytes = 64 * 1024; // control channel only; bulk data uses other channels

    public string Serialize() =>
        new JsonObject { ["v"] = Version, ["type"] = Type, ["payload"] = Payload.DeepClone() }.ToJsonString();

    public static bool TryParse(string json, out Envelope? envelope)
    {
        envelope = null;
        if (json.Length > MaxFrameBytes) return false;
        try
        {
            if (JsonNode.Parse(json) is not JsonObject o) return false;
            var type = o["type"]?.GetValue<string>();
            if (string.IsNullOrEmpty(type)) return false;
            var version = o["v"]?.GetValue<int>() ?? 0;
            if (version != CurrentVersion) return false;
            var payload = o["payload"] as JsonObject ?? new JsonObject();
            envelope = new Envelope(type, (JsonObject)payload.DeepClone(), version);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }

    public static Envelope Error(string code, string message) =>
        new(MessageTypes.Error, new JsonObject { ["code"] = code, ["message"] = message });
}
