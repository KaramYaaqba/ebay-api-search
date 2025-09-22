using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

public class SearchService : ISearchService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly ConcurrentDictionary<string, bool> _userSearchActive = new();
    private readonly string _clientId;
    private readonly string _clientSecret;
    private string? _accessToken;
    private DateTime _tokenExpiration;

     public SearchService(IHttpClientFactory httpClientFactory, IMemoryCache cache, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;

        // Read eBay API credentials from configuration or environment variables
        _clientId = config["EbayApi:ClientId"] 
            ?? config["EBAY_CLIENT_ID"]
            ?? throw new ArgumentNullException("EbayApi:ClientId or EBAY_CLIENT_ID environment variable is missing");
        _clientSecret = config["EbayApi:ClientSecret"] 
            ?? config["EBAY_CLIENT_SECRET"]
            ?? throw new ArgumentNullException("EbayApi:ClientSecret or EBAY_CLIENT_SECRET environment variable is missing");
    }

public async Task<List<ItemSummary>> SearchAsync(
    string userToken,
    string query,
    string? category = null,
    decimal? minPrice = null,
    decimal? maxPrice = null,
    string? listingType = null,
    string? sortOrder = null,
    string? marketplace = null)
{
    
    // Enforce one active search per account.
    if (_userSearchActive.ContainsKey(userToken))
    {
        return new List<ItemSummary>
        {
            //new ItemSummary("Only one search allowed per account", "", "", "", "")
        };
    }

    _userSearchActive[userToken] = true;
    try
    {
        // Create a cache key that combines the user token, query, and all filter parameters.
        string cacheKey = $"{userToken}:{query}:{category}:{minPrice}:{maxPrice}:{listingType}:{sortOrder}:{marketplace}";
        if (_cache.TryGetValue(cacheKey, out List<ItemSummary> cachedResults))
        {
            return cachedResults;
        }

        // Ensure we have a valid eBay access token.
        string accessToken = await GetAccessTokenAsync();

        // Call the eBay API with additional filter parameters.
        var results = await SearchEbayAsync(query, accessToken, category, minPrice, maxPrice, listingType, sortOrder, marketplace);

        // Cache the results for 60 seconds.
        _cache.Set(cacheKey, results, TimeSpan.FromSeconds(60));
        return results;
    }
    finally
    {
        _userSearchActive.TryRemove(userToken, out _);
    }
}
    public async Task<string> GetAccessTokenAsync()
    {
        if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _tokenExpiration)
        {
            return _accessToken; // Return cached token if still valid
        }

        using var httpClient = _httpClientFactory.CreateClient();
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_clientId}:{_clientSecret}"));
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "grant_type", "client_credentials" },
            { "scope", "https://api.ebay.com/oauth/api_scope" }
        });

        var request = new HttpRequestMessage(HttpMethod.Post, "https://api.ebay.com/identity/v1/oauth2/token")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Basic", credentials) },
            Content = content
        };

        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        // 🔹 Debug: Print raw JSON response
        string rawJson = await response.Content.ReadAsStringAsync();

        // Parse JSON manually
        var result = JsonSerializer.Deserialize<EbayTokenResponse>(rawJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        _accessToken = result?.AccessToken;
        _tokenExpiration = DateTime.UtcNow.AddSeconds(result?.ExpiresIn ?? 7200);

        return _accessToken ?? throw new Exception("Failed to retrieve eBay access token.");
    }

    private async Task<List<ItemSummary>> SearchEbayAsync(
        string query, 
        string accessToken,
        string? category = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? listingType = null, // e.g., "FIXED_PRICE" or "AUCTION"
        string? sortOrder = null,
        string? marketplace = null)
    {
        var currencyMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "EBAY_AU", "AUD" },  // eBay Australia
            { "EBAY_AT", "EUR" },  // eBay Austria
            { "EBAY_BE", "EUR" },  // eBay Belgium
            { "EBAY_CA", "CAD" },  // eBay Canada
            { "EBAY_CH", "CHF" },  // eBay Switzerland
            { "EBAY_CN", "CNY" },  // eBay China
            { "EBAY_CZ", "CZK" },  // eBay Czechia
            { "EBAY_DE", "EUR" },  // eBay Germany
            { "EBAY_DK", "DKK" },  // eBay Denmark
            { "EBAY_ES", "EUR" },  // eBay Spain
            { "EBAY_FI", "EUR" },  // eBay Finland
            { "EBAY_FR", "EUR" },  // eBay France
            { "EBAY_GB", "GBP" },  // eBay United Kingdom
            { "EBAY_GR", "EUR" },  // eBay Greece
            { "EBAY_HK", "HKD" },  // eBay Hong Kong
            { "EBAY_HU", "HUF" },  // eBay Hungary
            { "EBAY_ID", "IDR" },  // eBay Indonesia
            { "EBAY_IE", "EUR" },  // eBay Ireland
            { "EBAY_IL", "ILS" },  // eBay Israel
            { "EBAY_IN", "INR" },  // eBay India
            { "EBAY_IT", "EUR" },  // eBay Italy
            { "EBAY_JP", "JPY" },  // eBay Japan
            { "EBAY_MOTORS_US", "USD" }, // eBay Motors US
            { "EBAY_MY", "MYR" },  // eBay Malaysia
            { "EBAY_NL", "EUR" },  // eBay Netherlands
            { "EBAY_NO", "NOK" },  // eBay Norway
            { "EBAY_NZ", "NZD" },  // eBay New Zealand
            { "EBAY_PE", "PEN" },  // eBay Peru
            { "EBAY_PH", "PHP" },  // eBay Philippines
            { "EBAY_PL", "PLN" },  // eBay Poland
            { "EBAY_PR", "USD" },  // eBay Puerto Rico
            { "EBAY_PT", "EUR" },  // eBay Portugal
            { "EBAY_RU", "RUB" },  // eBay Russia
            { "EBAY_SE", "SEK" },  // eBay Sweden
            { "EBAY_SG", "SGD" },  // eBay Singapore
            { "EBAY_TH", "THB" },  // eBay Thailand
            { "EBAY_TW", "TWD" },  // eBay Taiwan
            { "EBAY_US", "USD" },  // eBay United States
            { "EBAY_VN", "VND" },  // eBay Vietnam
            { "EBAY_ZA", "ZAR" }   // eBay South Africa
        };
        
        var httpClient = _httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // If no marketplace is provided, default to EBAY_US (adjust as needed)
        if (string.IsNullOrEmpty(marketplace))
        {
            marketplace = "EBAY_US";
        }
        
        // Set the marketplace header.
        httpClient.DefaultRequestHeaders.Remove("X-EBAY-C-MARKETPLACE-ID");
        httpClient.DefaultRequestHeaders.Add("X-EBAY-C-MARKETPLACE-ID", marketplace);

        // Build the endpoint URL.
        var endpointBuilder = new StringBuilder("https://api.ebay.com/buy/browse/v1/item_summary/search?");
        endpointBuilder.Append($"q={Uri.EscapeDataString(query)}");

        // Add category filter if provided.
        if (!string.IsNullOrEmpty(category))
        {
            endpointBuilder.Append($"&category_ids={Uri.EscapeDataString(category)}");
        }

        // Build a list of filter expressions.
        var filterExpressions = new List<string>();
        if (minPrice.HasValue && maxPrice.HasValue)
        {
            filterExpressions.Add($"price:[{minPrice.Value.ToString(CultureInfo.InvariantCulture)}..{maxPrice.Value.ToString(CultureInfo.InvariantCulture)}]");
        }
        else if (minPrice.HasValue)
        {
            filterExpressions.Add($"price:[{minPrice.Value.ToString(CultureInfo.InvariantCulture)}..]");
        }
        else if (maxPrice.HasValue)
        {
            filterExpressions.Add($"price:[..{maxPrice.Value.ToString(CultureInfo.InvariantCulture)}]");
        }
        // Get the currency based on the selected marketplace, defaulting to USD if not found.
        string currencyCode = currencyMapping.ContainsKey(marketplace) ? currencyMapping[marketplace] : "USD";

        // Append the currency filter to your filter expression.
        filterExpressions.Add($"priceCurrency:{currencyCode}");

        if (!string.IsNullOrEmpty(listingType))
        {
            // The filter for buyingOptions should be in the format: buyingOptions:{FIXED_PRICE} or {AUCTION}
            filterExpressions.Add($"buyingOptions:{{{listingType}}}");
        }
        if (filterExpressions.Any())
        {
            // Join with commas as per documentation and escape the entire string.
            endpointBuilder.Append($"&filter={Uri.EscapeDataString(string.Join(",", filterExpressions))}");
        }

        // Set sort order; default to "newlyListed" if none is provided.
        string sortParam = !string.IsNullOrEmpty(sortOrder) ? sortOrder : "newlyListed";
        endpointBuilder.Append($"&sort={Uri.EscapeDataString(sortParam)}");

        string endpoint = endpointBuilder.ToString();

        // Optional: log the endpoint for debugging
        // Console.WriteLine("Endpoint: " + endpoint);

        var response = await httpClient.GetAsync(endpoint);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"eBay API error: {response.StatusCode} - {error}");
        }

        string rawJson = await response.Content.ReadAsStringAsync();
        
        var ebayResult = JsonSerializer.Deserialize<EbaySearchResponse>(
            rawJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        // Map and return only required fields.
        var results =  ebayResult?.ItemSummaries?.Select(item => new ItemSummary
        {
            Title      = item?.Title ?? "No title",
            Price      = item?.Price?.Value,
            Currency   = item?.Price?.Currency ?? "N/A",
            ListingType = string.Join(", ", item?.BuyingOptions ?? new List<string>()),
            ItemWebUrl  = item?.ItemWebUrl ?? "No URL",
            ImageUrl    = item?.Image?.ImageUrl ?? "No Image",
            SellerUsername          = item?.Seller?.Username ?? "No Seller",
            SellerFeedbackPercentage= item?.Seller?.FeedbackPercentage ?? "N/A",
            CurrentBidPrice         = item?.CurrentBidPrice?.Value,
            Condition = item?.Condition,
            SellerFeedbackScore = item.Seller.FeedbackScore.ToString(),
            // Listing times
            BuyingOptions = item.BuyingOptions,
            ItemCreationDate = item.ItemCreationDate,
            ItemEndDate = item.ItemEndDate,

        }).ToList() ?? new List<ItemSummary>();
        return results;
    }

}
