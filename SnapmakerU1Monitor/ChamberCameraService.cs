using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace SnapmakerU1Monitor;

/// <summary>
/// Network operations for the Snapmaker U1 chamber camera and cavity LED.
/// Kept separate from PrinterService so camera traffic cannot block status polling.
/// </summary>
public sealed class ChamberCameraService
{
    private readonly HttpClient _cameraHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    private readonly HttpClient _controlHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    public async Task<byte[]> GetSnapshotAsync(
        string printerIp,
        CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(printerIp))
            throw new InvalidOperationException("Printer IP address is not configured.");

        var cameraUri = new UriBuilder(
            Uri.UriSchemeHttp,
            printerIp.Trim())
        {
            Path = "/server/files/camera/monitor.jpg",
            Query = "t=" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            cameraUri.Uri);

        request.Headers.CacheControl = new CacheControlHeaderValue
        {
            NoCache = true,
            NoStore = true
        };
        request.Headers.Pragma.ParseAdd("no-cache");

        using HttpResponseMessage response = await _cameraHttp.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            token);

        response.EnsureSuccessStatusCode();

        byte[] imageBytes = await response.Content.ReadAsByteArrayAsync(token);

        if (imageBytes.Length == 0)
            throw new InvalidDataException("The camera returned an empty image.");

        if (imageBytes.Length > 4_000_000)
            throw new InvalidDataException("The camera image is larger than the allowed 4 MB limit.");

        return imageBytes;
    }

    public async Task SendCameraHeartbeatAsync(
        string printerIp,
        CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(printerIp))
            throw new InvalidOperationException("Printer IP address is not configured.");

        // Stock U1 starts its camera monitor over the printer's LAN WebSocket.
        // The parameters are required by the stock camera.start_monitor method.
        var websocketUri = new UriBuilder(
            Uri.UriSchemeWs,
            printerIp.Trim())
        {
            Path = "/websocket"
        }.Uri;

        using var timeoutCts =
            CancellationTokenSource.CreateLinkedTokenSource(token);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));

        using var socket = new ClientWebSocket();
        await socket.ConnectAsync(websocketUri, timeoutCts.Token);

        const string payload =
            "{\"jsonrpc\":\"2.0\",\"id\":101,\"method\":\"camera.start_monitor\",\"params\":{\"domain\":\"lan\",\"interval\":0}}";

        byte[] message = Encoding.UTF8.GetBytes(payload);

        await socket.SendAsync(
            new ArraySegment<byte>(message),
            WebSocketMessageType.Text,
            true,
            timeoutCts.Token);

        byte[] buffer = new byte[8192];
        using var responseBuffer = new MemoryStream();

        while (true)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                timeoutCts.Token);

            if (result.MessageType == WebSocketMessageType.Close)
                throw new HttpRequestException(
                    "Printer closed the camera WebSocket before acknowledging the request.");

            responseBuffer.Write(buffer, 0, result.Count);

            if (responseBuffer.Length > 512_000)
                throw new InvalidDataException(
                    "The camera WebSocket response is too large.");

            if (!result.EndOfMessage)
                continue;

            using JsonDocument reply =
                JsonDocument.Parse(responseBuffer.ToArray());

            responseBuffer.SetLength(0);

            JsonElement root = reply.RootElement;

            if (!root.TryGetProperty("id", out JsonElement id) ||
                id.ValueKind != JsonValueKind.Number ||
                !id.TryGetInt32(out int responseId) ||
                responseId != 101)
            {
                // Ignore unrelated notifications until the matching JSON-RPC reply arrives.
                continue;
            }

            if (root.TryGetProperty("error", out _))
                throw new HttpRequestException(
                    "The printer rejected the camera.start_monitor request.");

            return;
        }
    }

    public async Task SetChamberLightAsync(
        string printerIp,
        bool enabled,
        CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(printerIp))
            throw new InvalidOperationException("Printer IP address is not configured.");

        var endpoint = new UriBuilder(
            Uri.UriSchemeHttp,
            printerIp.Trim())
        {
            Path = "/printer/gcode/script"
        }.Uri;

        string script = enabled
            ? "SET_LED LED=cavity_led WHITE=1"
            : "SET_LED LED=cavity_led WHITE=0";

        string payload = JsonSerializer.Serialize(new { script });

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(
                payload,
                Encoding.UTF8,
                "application/json")
        };

        using HttpResponseMessage response =
            await _controlHttp.SendAsync(request, token);

        response.EnsureSuccessStatusCode();

        string responseJson =
            await response.Content.ReadAsStringAsync(token);

        using JsonDocument result = JsonDocument.Parse(responseJson);

        if (result.RootElement.TryGetProperty("error", out _))
            throw new HttpRequestException(
                "The printer rejected the chamber light command.");

        if (!result.RootElement.TryGetProperty("result", out _))
            throw new InvalidDataException(
                "The printer returned an unexpected chamber light response.");
    }
}
