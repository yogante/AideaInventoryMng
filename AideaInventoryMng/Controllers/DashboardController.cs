using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AideaInventoryMng.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<DashboardResponse>> GetDashboard()
        {
            var now = DateTime.UtcNow;

            // 今月の開始日時
            var currentMonthStart = new DateTime(
                now.Year,
                now.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

            // 直近6か月の開始日時
            var sixMonthsStart = currentMonthStart.AddMonths(-5);

            // 商品数
            var productCount = await _context.Products
                .CountAsync(p => p.DeletedAt == null);

            // 倉庫数
            var warehouseCount = await _context.Warehouses
                .CountAsync(w => w.DeletedAt == null);

            // 月別入庫・出庫件数
            var monthlyData = await _context.StockMovements
                .Where(m => m.OccurredAt >= sixMonthsStart
                && m.OccurredAt <= now)
                .GroupBy(m => new
                {
                    m.OccurredAt.Year,
                    m.OccurredAt.Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    ReceiptCount = g.Count(m => m.MovementType == "RECEIPT"),
                    IssueCount = g.Count(m => m.MovementType == "ISSUE")
                }).ToListAsync();

            // データがない月も0件として6か月分を作成
            var monthlyMovements = new List<MonthlyMovementSummary>();

            for (var i =0; i<6; i++)
            {
                var targetMonth = sixMonthsStart.AddMonths(i);

                var data = monthlyData.FirstOrDefault(x=>
                x.Year == targetMonth.Year
                && x.Month == targetMonth.Month);

                monthlyMovements.Add(new MonthlyMovementSummary
                {
                    Month = targetMonth.ToString("yyyy-MM"),
                    ReceiptCount = data?.ReceiptCount ?? 0,
                    IssueCount = data?.IssueCount ?? 0
                });
            }

            // 今月の入庫・出庫件数
            var currentMonthData = monthlyMovements.Last();

            // 在庫不足商品一覧
            var lowStockProducts = await _context.Products
                .Where(p => p.DeletedAt == null
                && p.MinStockQuantity.HasValue)
                .Select(p=> new LowStockProduct
                {
                    ProductId = p.Id,
                    ProductCode = p.ProductCode,
                    ProductName = p.Name,

                    AvailableQuantity = _context.Stocks
                    .Where(s => s.ProductId == p.Id
                    && s.Location.DeletedAt == null
                    && s.Location.Warehouse.DeletedAt == null
                    ).Select(s => (int?)(s.Quantity - s.ReservedQuantity))
                    .Sum() ?? 0,

                    MinStockQuantity = p.MinStockQuantity!.Value
                })
                .Where(p=>
                p.AvailableQuantity <= p.MinStockQuantity)
                .OrderBy(p => p.AvailableQuantity)
                .ToListAsync();



            // 最近の入出庫履歴10件
            var recentMovements = await _context.StockMovements
                .Where(m =>
                m.Product.DeletedAt == null
                && m.Location.DeletedAt == null
                && m.Location.Warehouse.DeletedAt == null)
                .OrderByDescending(m => m.OccurredAt)
                .Take(10)
                .Select(m => new RecentStockMovement
                {
                    Id = m.Id,
                    OccurredAt = m.OccurredAt,
                    MovementType = m.MovementType,
                    ProductCode = m.Product.ProductCode,
                    ProductName = m.Product.Name,
                    WarehouseName = m.Location.Warehouse.Name,
                    LocationCode = m.Location.LocationCode,
                    LocationName = m.Location.LocationName,
                    QuantityChange = m.QuantityChange
                }).ToListAsync();

            // Dashboardレスポンス作成
            var response = new DashboardResponse
            {
                Summary = new DashboardSummary
                {
                    ProductCount = productCount,
                    WarehouseCount = warehouseCount,
                    MonthlyReceiptCount = currentMonthData.ReceiptCount,
                    MonthlyIssueCount = currentMonthData.IssueCount,
                    LowStockProductCount = lowStockProducts.Count
                },
                MonthlyMovements = monthlyMovements,
                LowStockProducts = lowStockProducts,
                RecentMovements = recentMovements
            };

            return Ok(response);



        }
    }
}
