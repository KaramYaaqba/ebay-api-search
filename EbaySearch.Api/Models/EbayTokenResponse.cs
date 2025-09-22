using System.Text.Json.Serialization;

public class EbayTokenResponse
{
    [JsonPropertyName("access_token")]  // ✅ Ensure correct property mapping
    public string? AccessToken { get; set; }

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    [JsonPropertyName("token_type")]
    public string? TokenType { get; set; }
}