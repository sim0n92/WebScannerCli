using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class CookieInfo
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("value")]
    public required string Value { get; set; }

    [JsonPropertyName("domain")]
    public required string Domain { get; set; }

    [JsonPropertyName("path")]
    public required string Path { get; set; }

    [JsonPropertyName("expires")]
    public DateTime? Expires { get; set; }

    [JsonPropertyName("httpOnly")]
    public bool HttpOnly { get; set; }

    [JsonPropertyName("secure")]
    public bool Secure { get; set; }

    [JsonPropertyName("sameSite")]
    public string? SameSite { get; set; }

    [JsonPropertyName("category")]
    public required string Category { get; set; }

    [JsonPropertyName("isFirstParty")]
    public bool IsFirstParty { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CookieCategory
{
    Necessary,
    Preferences,
    Analytics,
    Marketing,
    Unknown
}
