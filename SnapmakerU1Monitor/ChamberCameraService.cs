using System.Net.Http.Headers;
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

        return imageBytes;
    }

    public async Task SendCameraHeartbeatAsync(
        string moonrakerBaseUrl,
        CancellationToken token = default)
    {
        Uri endpoint = BuildMoonrakerEndpoint(
            moonrakerBaseUrl,
            "/printer/rpc");

        const string payload =
            "{\"jsonrpc\":\"2.0\",\"method\":\"camera.start_monitor\",\"id\":101}";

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
    }

    public async Task SetChamberLightAsync(
        string moonrakerBaseUrl,
        bool enabled,
        CancellationToken token = default)
    {
        Uri endpoint = BuildMoonrakerEndpoint(
            moonrakerBaseUrl,
            "/printer/gcode/script");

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
    }

    private static Uri BuildMoonrakerEndpoint(
        string moonrakerBaseUrl,
        string path)
    {
        if (!Uri.TryCreate(
                moonrakerBaseUrl,
                UriKind.Absolute,
                out Uri? baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp &&
             baseUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "Moonraker address is not configured.");
        }

        return new UriBuilder(baseUri)
        {
            Path = path,
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
    }
}
