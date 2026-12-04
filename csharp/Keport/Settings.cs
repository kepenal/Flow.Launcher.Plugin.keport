namespace Keport;

public sealed class Settings
{
    public const string DefaultPorts = "21, 22, 25, 53, 80, 443, 3306, 3389, 5432, 8080";

    public string Language { get; set; } = "Auto";
    public string ApiUrl { get; set; } = "https://portchecker.io";
    public string CommonPorts { get; set; } = DefaultPorts;
}
