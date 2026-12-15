
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Issues;
using AideaInventoryMng.DTO.Reservations;
using AideaInventoryMng.Models;
using AideaInventoryMng.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AideaInventoryMng.Tests.Controllers
{
    public class IssuesControllerTests
    {
        [Fact]
        public async Task CreateIssue_ValidRequest_ReturnsCreatedAndUpdatesStock()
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

            try
            {
                // 在庫数量10の商品から5を出庫する
                var request = new CreateIssueRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    Quantity = 5,
                    Remarks = "出庫テスト"
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Issues",
                    request);

                // HTTP 201 Createdを確認
                Assert.Equal(
                    HttpStatusCode.Created,
                    response.StatusCode);

                // レスポンス内容を確認
                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.True(
                    json.GetProperty("movementId").GetInt64() > 0);

                // DBの在庫数量を確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(5, savedStock.Quantity);
                Assert.Equal(0, savedStock.ReservedQuantity);
                Assert.Equal(2, savedStock.Version);

                // 出庫履歴を確認
                var movement = await db.StockMovements
                    .AsNoTracking()
                    .SingleAsync(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId &&
                        m.MovementType == "ISSUE");

                Assert.Equal(-5, movement.QuantityChange);
                Assert.Equal("出庫テスト", movement.Remarks);
            }
            finally
            {
                // 出庫履歴を削除
                db.ChangeTracker.Clear();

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
        public async Task CreateIssue_ExceedsAvailableQuantity_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テスト用の在庫データを作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            // 在庫10のうち3を引当済みにする
            stock.ReservedQuantity = 3;

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            try
            {
                // 引当可能数量7を超える8を出庫する
                var request = new CreateIssueRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    Quantity = 8,
                    Remarks = "引当可能数量超過テスト"
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Issues",
                    request);

                // 409 Conflictを確認
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "INSUFFICIENT_STOCK",
                    json.GetProperty("code").GetString());

                // 在庫数量・引当数量・Versionが変わっていないことを確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(10, savedStock.Quantity);
                Assert.Equal(3, savedStock.ReservedQuantity);
                Assert.Equal(1, savedStock.Version);

                // 出庫履歴が作成されていないことを確認
                var movementCount = await db.StockMovements
                    .CountAsync(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId &&
                        m.MovementType == "ISSUE");

                Assert.Equal(0, movementCount);
            }
            finally
            {
                // 出庫履歴を削除
                db.ChangeTracker.Clear();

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
        public async Task CreateIssue_StockNotFound_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // 商品・ロケーション・倉庫を作成（在庫は登録しない）
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            try
            {
                var request = new CreateIssueRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    Quantity = 5,
                    Remarks = "在庫なしテスト"
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Issues",
                    request);

                // 409 Conflictを確認
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "INSUFFICIENT_STOCK",
                    json.GetProperty("code").GetString());

                // 在庫レコードが作成されていないことを確認
                var stockCount = await db.Stocks
                    .CountAsync(s =>
                        s.ProductId == stock.ProductId &&
                        s.LocationId == stock.LocationId);

                Assert.Equal(0, stockCount);
            }
            finally
            {
                // 商品・ロケーション・倉庫を削除
                db.ChangeTracker.Clear();

                var product = await db.Products
                    .SingleAsync(p => p.Id == stock.ProductId);

                var location = await db.Locations
                    .SingleAsync(l => l.Id == stock.LocationId);

                var warehouse = await db.Warehouses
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
        public async Task CreateIssue_StocktakeInProgress_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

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

                // 棚卸中に出庫APIを実行
                var request = new CreateIssueRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    Quantity = 5,
                    Remarks = "棚卸中の出庫テスト"
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Issues",
                    request);

                // 409 Conflictを確認
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "STOCKTAKE_IN_PROGRESS",
                    json.GetProperty("code").GetString());

                // 在庫数量・Versionが変更されていないことを確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(10, savedStock.Quantity);
                Assert.Equal(1, savedStock.Version);

                // 出庫履歴が作成されていないことを確認
                var movementCount = await db.StockMovements
                    .CountAsync(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId &&
                        m.MovementType == "ISSUE");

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

                // 出庫履歴を削除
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
        public async Task CreateIssue_ProductNotFound_ReturnsNotFound()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            var request = new CreateIssueRequest
            {
                ProductId = long.MaxValue,
                LocationId = 1,
                Quantity = 5
            };

            var response = await client.PostAsJsonAsync(
                "/api/Issues",
                request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            var json = await response.Content
                .ReadFromJsonAsync<JsonElement>();

            Assert.Equal(
                "NOT_FOUND",
                json.GetProperty("code").GetString());
        }



        [Fact]
        public async Task CreateIssue_LocationNotFound_ReturnsNotFound()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // 商品・ロケーション・倉庫を作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            try
            {
                var request = new CreateIssueRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = long.MaxValue,
                    Quantity = 5
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Issues",
                    request);

                Assert.Equal(
                    HttpStatusCode.NotFound,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "NOT_FOUND",
                    json.GetProperty("code").GetString());
            }
            finally
            {
                // 商品・ロケーション・倉庫を削除
                db.ChangeTracker.Clear();

                var product = await db.Products
                    .SingleAsync(p => p.Id == stock.ProductId);

                var location = await db.Locations
                    .SingleAsync(l => l.Id == stock.LocationId);

                var warehouse = await db.Warehouses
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

}
