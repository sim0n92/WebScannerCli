using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class ConsentBannerInfo
{
    [JsonPropertyName("detected")]
    public bool Detected { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("blocksBeforeConsent")]
    public bool BlocksBeforeConsent { get; set; }

    [JsonPropertyName("bannerText")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BannerText { get; set; }
}
