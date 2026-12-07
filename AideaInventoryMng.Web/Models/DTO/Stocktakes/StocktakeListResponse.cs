namespace AideaInventoryMng.Web.Models.DTO.Stocktakes
{
    public class StocktakeListResponse
    {
        public List<StocktakeListItemResponse> Items { get; set; } = new();

        public int TotalCount { get; set; }

        public int Page { get; set; }

        public int PageSize { get; set; }
    }
}
