using System.Net;
using System.Reflection;
using Flow.Launcher.Plugin;
using Xunit;

namespace Keport.Tests;

public class ParserTests
{
    private static readonly int[] Common = { 22, 80 };

    [Theory]
    [InlineData("example.com 443", "example.com", "443")]
    [InlineData("example.com 80 443", "example.com", "80,443")]
    [InlineData("example.com 80,443, 22", "example.com", "80,443,22")]
    [InlineData("example.com 8000-8003", "example.com", "8000,8001,8002,8003")]
    [InlineData("example.com:443", "example.com", "443")]
    [InlineData("example.com:80 443", "example.com", "80,443")]
    [InlineData("  1.1.1.1   53  53 ", "1.1.1.1", "53")]
    [InlineData("example.com", "example.com", "22,80")]
    [InlineData("https://example.com/a/b", "example.com", "22,80")]
    [InlineData("http://example.com:8080/x", "example.com", "8080")]
    public void ReadsHostAndPorts(string text, string host, string ports)
    {
        var request = Parser.Parse(text, Common);
        Assert.Null(request.Error);
        Assert.Equal(host, request.Host);
        Assert.Equal(ports, string.Join(",", request.Ports));
    }

    [Theory]
    [InlineData("", "usage")]
    [InlineData("443", "need_host")]
    [InlineData("example.com abc", "bad_port")]
    [InlineData("example.com 0", "bad_port")]
    [InlineData("example.com 65536", "bad_port")]
    [InlineData("example.com 90-80", "bad_port")]
    [InlineData("example.com 80-", "bad_port")]
    [InlineData("example.com 1-101", "too_many")]
    [InlineData("example.com 1-65535", "too_many")]
    [InlineData("::1 80", "bad_host")]
    public void RejectsBadInput(string text, string error) => Assert.Equal(error, Parser.Parse(text, Common).Error);

    [Fact]
    public void HundredPortsAreAllowed() => Assert.Equal(100, Parser.Parse("a.com 1-100", Common).Ports.Count);

    [Fact]
    public void CommonPortsSettingFallsBackWhenInvalid()
    {
        Assert.Equal(new[] { 1, 2, 3 }, Parser.CommonPorts("1, 2-3"));
        Assert.Equal(Parser.CommonPorts(Settings.DefaultPorts), Parser.CommonPorts("nonsense"));
        Assert.Equal(10, Parser.CommonPorts("").Count);
    }
}

public class Stub : HttpMessageHandler
{
    public HttpStatusCode Status = HttpStatusCode.OK;
    public string Body = """{"error":false,"msg":null,"check":[{"port":80,"status":true},{"port":22,"status":false}],"host":"example.com"}""";
    public Exception? Throw;
    public string? Url;
    public string? Sent;
    public int Calls;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        Url = request.RequestUri!.ToString();
        Sent = await request.Content!.ReadAsStringAsync(token);
        if (Throw != null) throw Throw;
        return new HttpResponseMessage(Status) { Content = new StringContent(Body) };
    }
}

public class ClientTests
{
    private static Task<Answer> Check(Stub stub, string url = "http://server:8080/") =>
        new Client(new HttpClient(stub)).CheckAsync(url, "example.com", new[] { 80, 22 }, CancellationToken.None);

    [Fact]
    public async Task PostsHostAndPorts()
    {
        var stub = new Stub();
        var answer = await Check(stub);
        Assert.Equal("http://server:8080/api/query", stub.Url);
        Assert.Equal("""{"host":"example.com","ports":[80,22]}""", stub.Sent);
        Assert.Equal(new[] { new Check(80, true), new Check(22, false) }, answer.Checks);
        Assert.Null(answer.Error);
    }

    [Fact]
    public async Task ShowsTheServersReason()
    {
        var stub = new Stub { Status = HttpStatusCode.BadRequest, Body = """{"error":true,"detail":"validation error","extra":[{"key":"host","message":"Hostname does not appear to resolve"}]}""" };
        Assert.Equal("Hostname does not appear to resolve", (await Check(stub)).Error);
    }

    [Theory]
    [InlineData("""{"error":true,"msg":"boom","check":[],"host":"a"}""", "boom")]
    [InlineData("<html>", "HTTP 200")]
    [InlineData("[]", "HTTP 200")]
    public async Task ReportsUnusableAnswers(string body, string error) => Assert.Equal(error, (await Check(new Stub { Body = body })).Error);

    [Fact]
    public async Task ReportsUnreachableServer()
    {
        var answer = await Check(new Stub { Throw = new HttpRequestException("no route") });
        Assert.True(answer.Unreachable);
        Assert.Equal("no route", answer.Error);
    }

    [Fact]
    public async Task ReportsBadServerAddress() => Assert.True((await Check(new Stub(), "not a url")).Unreachable);
}

public class FakeApi : DispatchProxy
{
    public readonly List<(string Method, object?[] Args)> Calls = new();
    public Settings Settings = new() { Language = "English" };

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        Calls.Add((method!.Name, args ?? Array.Empty<object?>()));
        if (method.Name == "LoadSettingJsonStorage") return Settings;
        return method.ReturnType.IsValueType && method.ReturnType != typeof(void) ? Activator.CreateInstance(method.ReturnType) : null;
    }
}

public class PluginTests
{
    private static async Task<(Main Plugin, FakeApi Api)> Load(Stub stub)
    {
        var api = DispatchProxy.Create<IPublicAPI, FakeApi>();
        var plugin = new Main(new Client(new HttpClient(stub)), TimeSpan.FromMilliseconds(20));
        await plugin.InitAsync(new PluginInitContext(new PluginMetadata(), api));
        return (plugin, (FakeApi)(object)api);
    }

    private static Query Typed(string search)
    {
        var query = new Query { ActionKeyword = "kp" };
        typeof(Query).GetProperty(nameof(Query.Search))!.SetValue(query, search);
        return query;
    }

    [Fact]
    public async Task ListsSummaryThenEachPort()
    {
        var (plugin, api) = await Load(new Stub());
        var results = await plugin.QueryAsync(Typed("example.com 80 22"), CancellationToken.None);
        Assert.Equal(new[] { "example.com: 1 open, 1 closed", "80  open", "22  closed" }, results.Select(r => r.Title));
        Assert.Equal(new[] { "Images/open.png", "Images/closed.png" }, results.Skip(1).Select(r => r.IcoPath));

        Assert.True(results[1].Action!(new ActionContext()));
        Assert.Equal("example.com:80 open", api.Calls.Last(c => c.Method == "CopyToClipboard").Args[0]);
        results[0].Action!(new ActionContext());
        Assert.Equal("example.com:80 open\nexample.com:22 closed", api.Calls.Last(c => c.Method == "CopyToClipboard").Args[0]);
    }

    [Fact]
    public async Task SinglePortHasNoSummary()
    {
        var stub = new Stub { Body = """{"error":false,"check":[{"port":80,"status":true}],"host":"a.com"}""" };
        var (plugin, _) = await Load(stub);
        Assert.Equal("80  open", Assert.Single(await plugin.QueryAsync(Typed("a.com 80"), CancellationToken.None)).Title);
    }

    [Fact]
    public async Task TypingOnCancelsBeforeAnythingIsSent()
    {
        var stub = new Stub();
        var (plugin, _) = await Load(stub);
        using var source = new CancellationTokenSource();
        var pending = plugin.QueryAsync(Typed("example.com 4"), source.Token);
        source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(0, stub.Calls);
    }

    [Fact]
    public async Task BadInputIsExplainedWithoutARequest()
    {
        var stub = new Stub();
        var (plugin, _) = await Load(stub);
        Assert.StartsWith("Invalid port", Assert.Single(await plugin.QueryAsync(Typed("a.com x"), CancellationToken.None)).Title);
        Assert.Equal(0, stub.Calls);
    }

    [Fact]
    public async Task UnreachableServerIsExplained()
    {
        var (plugin, _) = await Load(new Stub { Throw = new HttpRequestException("no route") });
        var result = Assert.Single(await plugin.QueryAsync(Typed("a.com 80"), CancellationToken.None));
        Assert.Equal("Cannot reach the server", result.Title);
        Assert.Contains("no route", result.SubTitle);
    }
}
