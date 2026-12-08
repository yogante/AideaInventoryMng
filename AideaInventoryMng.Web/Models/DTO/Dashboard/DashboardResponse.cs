namespace AideaInventoryMng.Web.Models.DTO.Dashboard
{
    public class DashboardResponse
    {
      
        public DashboardSummary Summary { get; set; } = new();

        public List<MonthlyMovementSummary> MonthlyMovements { get; set; } = new();

        public List<LowStockProduct> LowStockProducts { get; set; } = new();

        public List<RecentStockMovement> RecentMovements { get; set; } = new();
    }

    // Dashboard上部の集計情報
    public class DashboardSummary
    {
        public int ProductCount { get; set; }

        public int WarehouseCount { get; set; }

        public int MonthlyReceiptCount { get; set; }

        public int MonthlyIssueCount { get; set; }

        public int LowStockProductCount { get; set; }
    }

    // 月別入庫・出庫件数
    public class MonthlyMovementSummary
    {
        public string Month { get; set; } = string.Empty;

        public int ReceiptCount { get; set; }

        public int IssueCount { get; set; }
    }

    // 在庫不足商品
    public class LowStockProduct
    {
        public long ProductId { get; set; }

        public string ProductCode { get; set; } = string.Empty;

        public string ProductName { get; set; } = string.Empty;

        public int AvailableQuantity { get; set; }

        public int MinStockQuantity { get; set; }
    }

    // 最近の入出庫履歴
    public class RecentStockMovement
    {
        public long Id { get; set; }

        public DateTime OccurredAt { get; set; }

        public string MovementType { get; set; } = string.Empty;

        public string ProductCode { get; set; } = string.Empty;

        public string ProductName { get; set; } = string.Empty;

        public string WarehouseName { get; set; } = string.Empty;

        public string LocationCode { get; set; } = string.Empty;

        public string LocationName { get; set; } = string.Empty;

        public int QuantityChange { get; set; }
    }
    
}
