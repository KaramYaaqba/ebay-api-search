public interface ISearchService
{
    Task<List<ItemSummary>> SearchAsync(
        string userToken,
        string query,
        string? category = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? listingType = null,
        string? sortOrder = null,
        string? marketplace = null);
    Task<string> GetAccessTokenAsync();
}