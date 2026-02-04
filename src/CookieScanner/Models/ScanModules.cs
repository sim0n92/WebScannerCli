using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class ScanModules
{
    [JsonPropertyName("cookies")]
    public bool Cookies { get; set; } = true;

    [JsonPropertyName("seo")]
    public bool Seo { get; set; } = true;

    [JsonPropertyName("performance")]
    public bool Performance { get; set; } = true;

    [JsonPropertyName("legislative")]
    public bool Legislative { get; set; } = true;
}
