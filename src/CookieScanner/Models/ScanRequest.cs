using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class ScanRequest
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("maxPages")]
    public int MaxPages { get; set; } = 100;

    [JsonPropertyName("geminiApiKey")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GeminiApiKey { get; set; }

    [JsonPropertyName("modules")]
    public ScanModules Modules { get; set; } = new();

    [JsonPropertyName("discoveryLimit")]
    public int DiscoveryLimit { get; set; } = 0;

    public bool IsDiscoveryEnabled => DiscoveryLimit > 0;

    public int GetEffectiveMaxPages() => Math.Clamp(MaxPages, 1, 500);

    public bool IsModuleEnabled(string moduleName) => moduleName.ToLowerInvariant() switch
    {
        "cookies" => Modules.Cookies,
        "seo" => Modules.Seo,
        "performance" => Modules.Performance,
        "legislative" => Modules.Legislative,
        _ => false
    };
}
