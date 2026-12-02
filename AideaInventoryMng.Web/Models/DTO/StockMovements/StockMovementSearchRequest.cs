namespace AideaInventoryMng.Web.Models.DTO.StockMovements
{
    public class StockMovementSearchRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public DateTime? From { get; set; }

        public DateTime? To { get; set; }

        public long? ProductId { get; set; }

        public long? WarehouseId { get; set; }

        public long? LocationId { get; set; }

        public string? MovementType { get; set; }
    }
}