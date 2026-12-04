namespace Keport;

public static class Texts
{
    private static readonly Dictionary<string, (string En, string Tr)> All = new()
    {
        ["open"] = ("open", "açık"),
        ["closed"] = ("closed", "kapalı"),
        ["copy"] = ("Enter: copy", "Enter: kopyala"),
        ["copy_all"] = ("Enter: copy all results", "Enter: tüm sonucu kopyala"),
        ["summary"] = ("{0}: {1} open, {2} closed", "{0}: {1} açık, {2} kapalı"),
        ["usage"] = ("Type a host and ports", "Host ve port yaz"),
        ["usage_sub"] = ("example.com 80 443 • example.com:22 • example.com 8000-8010 • no port: common ports", "example.com 80 443 • example.com:22 • example.com 8000-8010 • portsuz: yaygın portlar"),
        ["need_host"] = ("Type the host first", "Önce host yaz"),
        ["need_host_sub"] = ("Example: example.com 443", "Örnek: example.com 443"),
        ["bad_host"] = ("Invalid host: {0}", "Geçersiz host: {0}"),
        ["bad_host_sub"] = ("Use a hostname or an IPv4 address", "Bir alan adı ya da IPv4 adresi yaz"),
        ["bad_port"] = ("Invalid port: {0}", "Geçersiz port: {0}"),
        ["bad_port_sub"] = ("Ports are 1-65535; a range looks like 8000-8010", "Portlar 1-65535 arasıdır; aralık 8000-8010 gibi yazılır"),
        ["too_many"] = ("Too many ports", "Çok fazla port"),
        ["too_many_sub"] = ("At most 100 ports per query", "Tek sorguda en fazla 100 port"),
        ["failed"] = ("Check failed", "Kontrol yapılamadı"),
        ["unreachable"] = ("Cannot reach the server", "Sunucuya ulaşılamıyor"),
        ["unreachable_sub"] = ("Check the server address in settings. {0}", "Ayarlardaki sunucu adresini kontrol et. {0}"),
        ["s_language"] = ("Language", "Dil"),
        ["s_server"] = ("portchecker.io address", "portchecker.io adresi"),
        ["s_ports"] = ("Ports checked when none are typed", "Port yazılmazsa kontrol edilecekler"),
        ["s_footer"] = (
            "Keyword (default: kp): change it with Flow's own \"Action keyword\" button on this page.\nChecks are made from the server, not from this PC.",
            "Anahtar kelime (varsayılan: kp): bu sayfadaki Flow'un \"Action keyword\" düğmesinden değiştirilir.\nKontroller bu bilgisayardan değil sunucudan yapılır."),
    };

    public static string Get(string language, string key, params object[] args)
    {
        var (en, tr) = All[key];
        var text = language == "tr" ? tr : en;
        return args.Length == 0 ? text : string.Format(text, args);
    }
}
