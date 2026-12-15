using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Receipts;
using AideaInventoryMng.Models;
using AideaInventoryMng.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AideaInventoryMng.Tests.Controllers
{
    public class ReceiptsControllerTests
    {
        [Fact]
        public async Task CreateReceipt_ValidRequest_ReturnsCreatedAndUpdatesStock()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テスト用の倉庫・ロケーション・商品・在庫を作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            // 入庫数量5の商品を入庫する
            var request = new CreateReceiptRequest
            {
                ProductId = stock.ProductId,
                LocationId = stock.LocationId,
                Quantity = 5,
                Remarks = "xUnit入庫テスト"
            };

            try
            {
                // 入庫APIを呼び出す
                var response = await client.PostAsJsonAsync(
                    "/api/Receipts", request);

                // HTTP 201 Createdを確認
                Assert.Equal(
                    HttpStatusCode.Created,
                    response.StatusCode);

                // API実行後の在庫をDBから再取得
                db.ChangeTracker.Clear();

                var updatedStock = await db.Stocks
                    .SingleAsync(s => s.Id == stock.Id);

                // 在庫数量が10から15に増えていることを確認
                Assert.Equal(15, updatedStock.Quantity);

                // 在庫バージョンが1から2に増えていることを確認
                Assert.Equal(2, updatedStock.Version);

                // 入庫履歴が登録されていることを確認
                var movement = await db.StockMovements
                    .SingleAsync(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId &&
                        m.MovementType == "RECEIPT");

                Assert.Equal(5, movement.QuantityChange);
                Assert.Equal("xUnit入庫テスト", movement.Remarks);
            }
            finally
            {
                // 今回のテストで作成された入庫履歴を先に削除
                var movements = await db.StockMovements
                    .Where(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId)
                    .ToListAsync();

                db.StockMovements.RemoveRange(movements);
                await db.SaveChangesAsync();

                // 在庫・商品・ロケーション・倉庫を削除
                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }


        [Fact]
        public async Task CreateReceipt_NoExistingStock_CreatesNewStock()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テスト用の倉庫・ロケーション・商品を作成
            // Stockはまだ作成しない
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            var productId = stock.ProductId;
            var locationId = stock.LocationId;

            try
            {
                // 入庫APIを呼び出す
                var request = new CreateReceiptRequest
                {
                    ProductId = productId,
                    LocationId = locationId,
                    Quantity = 5,
                    Remarks = "新規在庫作成テスト"
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Receipts", request);

                // HTTP 201 Createdを確認
                Assert.Equal(
                    HttpStatusCode.Created,
                    response.StatusCode);

                // 新しい在庫が作成されていることを確認
                var newStock = await db.Stocks
                    .SingleAsync(s =>
                        s.ProductId == productId &&
                        s.LocationId == locationId);

                Assert.Equal(5, newStock.Quantity);
                Assert.Equal(0, newStock.ReservedQuantity);
                Assert.Equal(1, newStock.Version);

                // 入庫履歴が登録されていることを確認
                var movement = await db.StockMovements
                    .SingleAsync(m =>
                        m.ProductId == productId &&
                        m.LocationId == locationId &&
                        m.MovementType == "RECEIPT");

                Assert.Equal(5, movement.QuantityChange);
                Assert.Equal("新規在庫作成テスト", movement.Remarks);
            }
            finally
            {
                // 入庫履歴を先に削除
                var movements = await db.StockMovements
                    .Where(m =>
                        m.ProductId == productId &&
                        m.LocationId == locationId)
                    .ToListAsync();

                db.StockMovements.RemoveRange(movements);
                await db.SaveChangesAsync();

                // 新しく作成された在庫を削除
                var newStock = await db.Stocks
                    .SingleOrDefaultAsync(s =>
                        s.ProductId == productId &&
                        s.LocationId == locationId);

                if (newStock != null)
                {
                    await StockTestCleanup.CleanupStockAsync(db, newStock);
                }
                else
                {
                    // 在庫が作成されなかった場合も基本データを削除
                    db.ChangeTracker.Clear();

                    var product = await db.Products
                        .IgnoreQueryFilters()
                        .SingleAsync(p => p.Id == productId);

                    var location = await db.Locations
                        .IgnoreQueryFilters()
                        .SingleAsync(l => l.Id == locationId);

                    var warehouse = await db.Warehouses
                        .IgnoreQueryFilters()
                        .SingleAsync(w => w.Id == location.WarehouseId);

                    db.Products.Remove(product);
                    await db.SaveChangesAsync();

                    db.Locations.Remove(location);
                    await db.SaveChangesAsync();

                    db.Warehouses.Remove(warehouse);
                    await db.SaveChangesAsync();
                }
            }
        }

        [Fact]
        public async Task CreateReceipt_ProductNotFound_ReturnsNotFound()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            var request = new CreateReceiptRequest
            {
                ProductId = long.MaxValue,
                LocationId = 1,
                Quantity = 5
            };

            var response = await client.PostAsJsonAsync(
                "/api/Receipts", request);

            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);
        }



        [Fact]
        public async Task CreateReceipt_LocationNotFound_ReturnsNotFound()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テスト用の商品などを作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            var productId = stock.ProductId;

            try
            {
                var request = new CreateReceiptRequest
                {
                    ProductId = productId,
                    LocationId = long.MaxValue,
                    Quantity = 5
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Receipts", request);

                Assert.Equal(
                    HttpStatusCode.NotFound,
                    response.StatusCode);
            }
            finally
            {
                // 商品・ロケーション・倉庫を削除
                db.ChangeTracker.Clear();

                var product = await db.Products
                    .IgnoreQueryFilters()
                    .SingleAsync(p => p.Id == productId);

                var location = await db.Locations
                    .IgnoreQueryFilters()
                    .SingleAsync(l => l.Id == stock.LocationId);

                var warehouse = await db.Warehouses
                    .IgnoreQueryFilters()
                    .SingleAsync(w => w.Id == location.WarehouseId);

                db.Products.Remove(product);
                await db.SaveChangesAsync();

                db.Locations.Remove(location);
                await db.SaveChangesAsync();

                db.Warehouses.Remove(warehouse);
                await db.SaveChangesAsync();
            }
        }
        [Fact]
        public async Task CreateReceipt_StocktakeInProgress_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            // テスト用の在庫データを作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            // 在庫のロケーションから倉庫IDを取得
            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

            // 棚卸データを作成
            var stocktake = new Stocktake
            {
                WarehouseId = location.WarehouseId,
                StocktakeDate = new DateOnly(2026, 12, 15),
                Status = "DRAFT",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            db.Stocktakes.Add(stocktake);
            await db.SaveChangesAsync();

            try
            {
                // 棚卸開始APIを実行
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                // 棚卸中に入庫APIを実行
                var request = new CreateReceiptRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    Quantity = 5,
                    Remarks = "棚卸中の入庫テスト"
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Receipts",
                    request);

                // 409 Conflict になることを確認
                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "STOCKTAKE_IN_PROGRESS",
                    json.GetProperty("code").GetString());

                // 在庫数量・バージョンが変更されていないことを確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(10, savedStock.Quantity);
                Assert.Equal(1, savedStock.Version);

                // 入庫履歴が作成されていないことを確認
                var movementCount = await db.StockMovements
                    .CountAsync(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId &&
                        m.MovementType == "RECEIPT");

                Assert.Equal(0, movementCount);
            }
            finally
            {
                // 棚卸明細を削除
                db.ChangeTracker.Clear();

                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);
                await db.SaveChangesAsync();

                // 棚卸データを削除
                var savedStocktake = await db.Stocktakes
                    .SingleAsync(s => s.Id == stocktake.Id);

                db.Stocktakes.Remove(savedStocktake);
                await db.SaveChangesAsync();

                // 入庫履歴を削除
                var movements = await db.StockMovements
                    .Where(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId)
                    .ToListAsync();

                db.StockMovements.RemoveRange(movements);
                await db.SaveChangesAsync();

                // 在庫・商品・ロケーション・倉庫を削除
                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }
    }
}
