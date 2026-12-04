using System.Text;
using System.Text.Json;

namespace Keport;

public sealed record Check(int Port, bool Open);

public sealed record Answer(IReadOnlyList<Check> Checks, string? Error = null, bool Unreachable = false);

public sealed class Client
{
    private readonly HttpClient _http;

    public Client(HttpClient http) => _http = http;

    public async Task<Answer> CheckAsync(string server, string host, IReadOnlyList<int> ports, CancellationToken token)
    {
        if (!Uri.TryCreate(server.Trim().TrimEnd('/') + "/api/query", UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
            return Down(server);

        var body = JsonSerializer.Serialize(new { host, ports });
        try
        {
            using var content = new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await _http.PostAsync(url, content, token);
            return Read(await response.Content.ReadAsStringAsync(token), (int)response.StatusCode);
        }
        catch (HttpRequestException e)
        {
            return Down(e.Message);
        }
        catch (OperationCanceledException e) when (!token.IsCancellationRequested)
        {
            return Down(e.Message);
        }
    }

    private static Answer Read(string body, int status)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.False)
                return new Answer(root.GetProperty("check").EnumerateArray()
                    .Select(c => new Check(c.GetProperty("port").GetInt32(), c.GetProperty("status").GetBoolean()))
                    .ToList());

            if (root.TryGetProperty("extra", out var extra) && extra.ValueKind == JsonValueKind.Array && extra.GetArrayLength() > 0
                && extra[0].TryGetProperty("message", out var message))
                return Failed(message.ToString());
            foreach (var name in new[] { "msg", "detail" })
                if (root.TryGetProperty(name, out var text) && text.ValueKind == JsonValueKind.String)
                    return Failed(text.GetString()!);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
        }
        return Failed($"HTTP {status}");
    }

    private static Answer Failed(string error) => new(Array.Empty<Check>(), error);

    private static Answer Down(string error) => new(Array.Empty<Check>(), error, true);
}
