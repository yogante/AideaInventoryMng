namespace AideaInventoryMng.Web.Models.DTO.Stocks
{
    public class StockListResponse
    {
        // 在庫一覧
        public List<StockResponse> Items { get; set; } = new();

        // 総件数
        public int TotalCount { get; set; }

        // 現在のページ
        public int Page { get; set; }

        // 1ページの表示件数
        public int PageSize { get; set; }
    }
}
