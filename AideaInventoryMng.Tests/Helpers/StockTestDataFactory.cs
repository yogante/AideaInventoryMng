
using AideaInventoryMng.Data;
using AideaInventoryMng.Models;

namespace AideaInventoryMng.Tests.Helpers
{
    public static class StockTestDataFactory
    {
        public static async Task<Stock> CreateValidStockAsync(ApplicationDbContext db)
        {
            // 倉庫を作成
            var warehouse = new Warehouse
            {
                Name = "テスト倉庫",
                Code = "T" + Guid.NewGuid().ToString("N")[..19]
            };

            db.Warehouses.Add(warehouse);
            await db.SaveChangesAsync();

            // 保管場所と商品を作成
            var location = new Location
            {
                WarehouseId = warehouse.Id,
                LocationCode = "TEST-LOC",
                LocationName = "テスト保管場所"
            };

            var product = new Product
            {
                ProductCode = $"TEST-{Guid.NewGuid():N}",
                Name = "テスト商品",
                Unit = "個",
                Price = 100
            };

            db.Locations.Add(location);
            db.Products.Add(product);
            await db.SaveChangesAsync();

            // 正常な在庫データを返す
            return new Stock
            {
                ProductId = product.Id,
                LocationId = location.Id,
                Quantity = 10,
                ReservedQuantity = 0,
                Version = 1
            };
        }
    }
}
