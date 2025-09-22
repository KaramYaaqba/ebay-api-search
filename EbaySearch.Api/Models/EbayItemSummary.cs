public class EbayItemSummary
{
    public string ItemId { get; set; }
    public string Title { get; set; }
    public EbayPrice Price { get; set; }
    public EbayPrice CurrentBidPrice { get; set; }
    public List<string> BuyingOptions { get; set; }
    public EbaySellerInfo Seller { get; set; }
    public string Condition { get; set; }
    public string ConditionId { get; set; }
    public DateTime? ItemCreationDate { get; set; }
    public DateTime? ItemEndDate { get; set; }
    public string ItemWebUrl { get; set; }
    public EbayImage Image { get; set; }
    //public List<EbayImage> AdditionalImages { get; set; }
}