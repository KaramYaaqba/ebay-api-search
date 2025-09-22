public class ItemSummary
{
    public string Title { get; set; }
    public string ListingType { get; set; }      // e.g., "Buy It Now", "Auction", or combination
    public string Condition { get; set; }
    public string SellerUsername { get; set; }
    public string SellerFeedbackPercentage { get; set; }
    public string SellerFeedbackScore { get; set; }
    
    public string? Price { get; set; }          // Buy It Now price, if any
    public string Currency { get; set; }         // e.g., GBP, USD, etc.

    public string? CurrentBidPrice { get; set; } // Auction bid price, if any

    public DateTime? ItemCreationDate { get; set; }
    public DateTime? ItemEndDate { get; set; }

    public string ItemWebUrl { get; set; }
    public string ImageUrl { get; set; }
    public IList<string> BuyingOptions { get; set; }
}