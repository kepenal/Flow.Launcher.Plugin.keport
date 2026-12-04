namespace Keport;

public sealed record Request(string Host, IReadOnlyList<int> Ports, string? Error = null, string Detail = "");

public static class Parser
{
    public const int MaxPorts = 100;

    public static Request Parse(string text, IReadOnlyList<int> common)
    {
        var parts = text.Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return Fail("usage");

        var host = parts[0];
        var tokens = parts.Skip(1).ToList();

        if (host.Contains("://"))
        {
            if (!Uri.TryCreate(host, UriKind.Absolute, out var uri) || uri.Host.Length == 0) return Fail("bad_host", host);
            host = uri.Host;
            if (!uri.IsDefaultPort) tokens.Insert(0, uri.Port.ToString());
        }
        else if (host.IndexOf(':') is var colon && colon >= 0)
        {
            if (colon != host.LastIndexOf(':')) return Fail("bad_host", host);
            if (colon < host.Length - 1) tokens.Insert(0, host[(colon + 1)..]);
            host = host[..colon];
        }

        if (host.Length is 0 or > 253 || host.Contains('/') || host.StartsWith('[')) return Fail("bad_host", parts[0]);
        if (host.All(c => char.IsAsciiDigit(c) || c == '-')) return Fail("need_host");

        if (tokens.Count == 0) return new Request(host, common);

        var (ports, error, detail) = Ports(tokens);
        return error == null ? new Request(host, ports) : Fail(error, detail);
    }

    public static IReadOnlyList<int> CommonPorts(string setting)
    {
        var (ports, error, _) = Ports(setting.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries));
        return error == null && ports.Count > 0 ? ports : CommonPorts(Settings.DefaultPorts);
    }

    private static (List<int> Ports, string? Error, string Detail) Ports(IEnumerable<string> tokens)
    {
        var ports = new List<int>();
        var seen = new HashSet<int>();
        foreach (var token in tokens)
        {
            var ends = token.Split('-');
            if (ends.Length > 2 || !Port(ends[0], out var first) || !Port(ends[^1], out var last) || last < first)
                return (ports, "bad_port", token);
            for (var port = first; port <= last; port++)
            {
                if (!seen.Add(port)) continue;
                if (ports.Count == MaxPorts) return (ports, "too_many", token);
                ports.Add(port);
            }
        }
        return (ports, null, "");
    }

    private static bool Port(string text, out int port) =>
        int.TryParse(text, System.Globalization.NumberStyles.None, null, out port) && port is >= 1 and <= 65535;

    private static Request Fail(string error, string detail = "") => new("", Array.Empty<int>(), error, detail);
}
