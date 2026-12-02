namespace AideaInventoryMng.Web.Models.DTO.StockMovements
{
    public class StockMovementListResponse
    {
        public long Id { get; set; }

        public long ProductId { get; set; }

        public string ProductCode { get; set; } = string.Empty;

        public string ProductName { get; set; } = string.Empty;

        public long WarehouseId { get; set; }

        public string WarehouseCode { get; set; } = string.Empty;

        public long LocationId { get; set; }

        public string LocationCode { get; set; } = string.Empty;

        public string MovementType { get; set; } = string.Empty;

        public int QuantityChange { get; set; }

        public long? TransferNo { get; set; }

        public DateTime OccurredAt { get; set; }

        public string? Remarks { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}