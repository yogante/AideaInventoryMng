using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.Data;
using AideaInventoryMng.Models;
using Microsoft.EntityFrameworkCore;

namespace AideaInventoryMng.Tests.Helpers
{
    public static class StockTestCleanup
    {


        public static async Task CleanupStockAsync(
            ApplicationDbContext db,
            Stock stock)
        {
            // 古いエンティティの追跡情報をすべて破棄
            db.ChangeTracker.Clear();

            // DBから最新データを取得
            var savedStock = await db.Stocks
                .IgnoreQueryFilters()
                .SingleAsync(s => s.Id == stock.Id);

            var product = await db.Products
                .IgnoreQueryFilters()
                .SingleAsync(p => p.Id == stock.ProductId);

            var location = await db.Locations
                .IgnoreQueryFilters()
                .SingleAsync(l => l.Id == stock.LocationId);

            var warehouse = await db.Warehouses
                .IgnoreQueryFilters()
                .SingleAsync(w => w.Id == location.WarehouseId);

            // 在庫を削除
            db.Stocks.Remove(savedStock);
            await db.SaveChangesAsync();

            // 商品を削除
            db.Products.Remove(product);
            await db.SaveChangesAsync();

            // ロケーションを削除
            db.Locations.Remove(location);
            await db.SaveChangesAsync();

            // 倉庫を削除
            db.Warehouses.Remove(warehouse);
            await db.SaveChangesAsync();
        }

    }


}
