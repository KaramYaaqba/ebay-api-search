public interface IEbayApiClient
{
    Task<List<ItemSummary>> SearchAsync(string query);
}
