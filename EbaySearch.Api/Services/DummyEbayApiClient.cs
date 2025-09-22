public class DummyEbayApiClient : IEbayApiClient
{
    public async Task<List<ItemSummary>> SearchAsync(string query)
    {
        // Simulate an API call delay and return dummy data.
        await Task.Delay(500);
        return new List<ItemSummary>
        {
            /*new ItemSummary($"{query} - Latest Listing", 
                            "20 USD",
                            "Fix_Price",
                            $"https://www.ebay.com/itm/dummy", 
                            $"https://affiliates.ebay.com/itm/dummy")
            */
        };
    }
}