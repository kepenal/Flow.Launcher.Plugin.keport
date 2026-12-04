using System.Globalization;
using System.Windows.Controls;
using Flow.Launcher.Plugin;

namespace Keport;

public class Main : IAsyncPlugin, ISettingProvider
{
    private const string Icon = "Images/icon.png";
    private const string OpenIcon = "Images/open.png";
    private const string ClosedIcon = "Images/closed.png";

    private readonly Client _client;
    private readonly TimeSpan _delay;
    private PluginInitContext _context = null!;
    private Settings _settings = null!;

    public Main() : this(new Client(new HttpClient { Timeout = TimeSpan.FromSeconds(120) }), TimeSpan.FromMilliseconds(500))
    {
    }

    public Main(Client client, TimeSpan delay)
    {
        _client = client;
        _delay = delay;
    }

    public Task InitAsync(PluginInitContext context)
    {
        _context = context;
        _settings = context.API.LoadSettingJsonStorage<Settings>();
        return Task.CompletedTask;
    }

    public Control CreateSettingPanel() => new SettingsView(_settings, () => _context.API.SaveSettingJsonStorage<Settings>());

    public async Task<List<Result>> QueryAsync(Query query, CancellationToken token)
    {
        var language = Language(_settings);
        string T(string key, params object[] args) => Texts.Get(language, key, args);

        var request = Parser.Parse(query.Search, Parser.CommonPorts(_settings.CommonPorts));
        if (request.Error != null)
            return new List<Result> { Row(T(request.Error, request.Detail), T(request.Error + "_sub"), Icon, null) };

        await Task.Delay(_delay, token);
        var answer = await _client.CheckAsync(_settings.ApiUrl, request.Host, request.Ports, token);
        token.ThrowIfCancellationRequested();

        if (answer.Error != null)
            return new List<Result>
            {
                Row(T(answer.Unreachable ? "unreachable" : "failed"),
                    answer.Unreachable ? T("unreachable_sub", answer.Error) : answer.Error, ClosedIcon, answer.Error),
            };

        var lines = answer.Checks.Select(c => $"{request.Host}:{c.Port} {T(c.Open ? "open" : "closed")}").ToList();
        var results = answer.Checks
            .Select((c, i) => Row($"{c.Port}  {T(c.Open ? "open" : "closed")}", $"{request.Host} • {T("copy")}", c.Open ? OpenIcon : ClosedIcon, lines[i]))
            .ToList();

        if (results.Count > 1)
        {
            var open = answer.Checks.Count(c => c.Open);
            results.Insert(0, Row(T("summary", request.Host, open, answer.Checks.Count - open), T("copy_all"), Icon, string.Join("\n", lines)));
        }

        for (var i = 0; i < results.Count; i++) results[i].Score = 10000 - i * 10;
        return results;
    }

    internal static string Language(Settings settings) => settings.Language switch
    {
        "Türkçe" => "tr",
        "Auto" when CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" => "tr",
        _ => "en",
    };

    private Result Row(string title, string subTitle, string icon, string? copy) => new()
    {
        Title = title,
        SubTitle = subTitle,
        IcoPath = icon,
        AddSelectedCount = false,
        CopyText = copy ?? title,
        Action = _ =>
        {
            if (copy == null) return false;
            _context.API.CopyToClipboard(copy, false, true);
            return true;
        },
    };
}
