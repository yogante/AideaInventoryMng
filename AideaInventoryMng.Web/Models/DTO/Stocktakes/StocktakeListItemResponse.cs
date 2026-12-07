namespace AideaInventoryMng.Web.Models.DTO.Stocktakes
{
    public class StocktakeListItemResponse
    {
        public long Id { get; set; }

        public long WarehouseId { get; set; }

        public string WarehouseCode { get; set; } = string.Empty;

        public string WarehouseName { get; set; } = string.Empty;

        public DateOnly StocktakeDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public int LineCount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}
