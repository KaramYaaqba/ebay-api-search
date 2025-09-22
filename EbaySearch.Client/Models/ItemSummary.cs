public class ItemSummary
{
    // Basic product details
    public string Title { get; set; }
    
    // Buying options information (e.g., "AUCTION", "FIXED_PRICE", or both)
    public List<string> BuyingOptions { get; set; }
    
    // Pricing details: use nullable decimals for numeric values
    public string? Price { get; set; }          // For Buy It Now listings
    public string? CurrentBidPrice { get; set; }  // For Auction listings
    public string Currency { get; set; }           // Currency code (e.g., GBP, USD)
    public string Condition { get; set; }
    
    // Seller details
    public string SellerUsername { get; set; }
    public string SellerFeedbackPercentage { get; set; }
    public string SellerFeedbackScore { get; set; }
    
    // Listing time details
    public DateTime? ItemCreationDate { get; set; }
    public DateTime? ItemEndDate { get; set; }
    
    // URLs for item and images
    public string ItemWebUrl { get; set; }           // eBay URL for the item
    public string AffiliateUrl { get; set; }  // Affiliate URL (if applicable)
    public string ImageUrl { get; set; }      // Main image URL

    // Constructor to initialize all properties
    public ItemSummary(
        string title,
        List<string> buyingOptions,
        string? price,
        string? currentBidPrice,
        string currency,
        string sellerUsername,
        string sellerFeedbackPercentage,
        DateTime? itemCreationDate,
        DateTime? itemEndDate,
        string ItemWebUrl,
        string affiliateUrl,
        string imageUrl)
    {
        Title = title;
        BuyingOptions = buyingOptions;
        Price = price;
        CurrentBidPrice = currentBidPrice;
        Currency = currency;
        SellerUsername = sellerUsername;
        SellerFeedbackPercentage = sellerFeedbackPercentage;
        ItemCreationDate = itemCreationDate;
        ItemEndDate = itemEndDate;
        ItemWebUrl = ItemWebUrl;
        AffiliateUrl = affiliateUrl;
        ImageUrl = imageUrl;
    }
    
    // Optional: parameterless constructor (if needed for model binding)
    public ItemSummary() { }
}
