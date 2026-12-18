using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Reservations;
using AideaInventoryMng.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AideaInventoryMng.Tests.Helpers;

namespace AideaInventoryMng.Tests.Controllers
{
    public class StocksControllerTests
    {
        [Fact]
        public async Task ApiFactory_CanConnectToTestDatabase()
        {
            // APIをテスト用Webサーバーとして起動
            using var factory = new StockApiFactory();

            // APIのサービスコンテナからDBコンテキストを取得
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var databaseName = db.Database.GetDbConnection().Database;

            Assert.Equal("aidea_inventory_test_db", databaseName);

            // テストDBへの接続を確認
            var canConnect = await db.Database.CanConnectAsync();

            Assert.True(canConnect);
        }


        [Fact]
        public async Task Reserve_ValidRequest_ReturnsOkAndUpdatesStock()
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

            // Reserve APIを呼び出す
            var request = new CreateReservationRequest
            {
                ProductId = stock.ProductId,
                LocationId = stock.LocationId,
                Quantity = 3
            };

            try
            {
                var response = await client.PostAsJsonAsync(
                    "/api/Stocks/reserve", request);

                // HTTPステータスを確認
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                // レスポンス内容を確認
                var json = await response.Content.ReadAsStringAsync();
                using var document = JsonDocument.Parse(json);

                var root = document.RootElement;

                Assert.Equal(
                    3,
                    root.GetProperty("reservedQuantity").GetInt32());

                Assert.Equal(
                    7,
                    root.GetProperty("availableQuantity").GetInt32());

                Assert.Equal(
                    2,
                    root.GetProperty("version").GetInt32());

                // DBの在庫も更新されていることを確認
                await db.Entry(stock).ReloadAsync();

                Assert.Equal(3, stock.ReservedQuantity);
                Assert.Equal(7, stock.AvailableQuantity);
                Assert.Equal(2, stock.Version);
            }
            finally
            {
                // テストで作成したデータだけを削除
                var location = await db.Locations
                    .IgnoreQueryFilters()
                    .SingleAsync(l => l.Id == stock.LocationId);

                var product = await db.Products
                    .IgnoreQueryFilters()
                    .SingleAsync(p => p.Id == stock.ProductId);

                var warehouse = await db.Warehouses
                    .IgnoreQueryFilters()
                    .SingleAsync(w => w.Id == location.WarehouseId);

                db.Stocks.Remove(stock);
                db.Products.Remove(product);
                db.Locations.Remove(location);
                db.Warehouses.Remove(warehouse);

                await db.SaveChangesAsync();
            }
        }

        [Fact]
        public async Task Reserve_InsufficientStock_ReturnsConflict()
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

            // Reserve APIを呼び出す
            var request = new CreateReservationRequest
            {
                ProductId = stock.ProductId,
                LocationId = stock.LocationId,
                Quantity = 11
            };

            try
            {
                // 在庫数量を超える引当を要求
                var response = await client.PostAsJsonAsync(
                    "/api/Stocks/reserve", request);

                // 409 Conflictが返ることを確認
                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

                // 在庫が変更されていないことを確認
                await db.Entry(stock).ReloadAsync();

                Assert.Equal(10, stock.Quantity);
                Assert.Equal(0, stock.ReservedQuantity);
                Assert.Equal(10, stock.AvailableQuantity);
                Assert.Equal(1, stock.Version);

            }
            finally
            {
                // テストで作成したデータだけを削除
                var location = await db.Locations
                    .IgnoreQueryFilters()
                    .SingleAsync(l => l.Id == stock.LocationId);

                var product = await db.Products
                    .IgnoreQueryFilters()
                    .SingleAsync(p => p.Id == stock.ProductId);

                var warehouse = await db.Warehouses
                    .IgnoreQueryFilters()
                    .SingleAsync(w => w.Id == location.WarehouseId);

                db.Stocks.Remove(stock);
                db.Products.Remove(product);
                db.Locations.Remove(location);
                db.Warehouses.Remove(warehouse);

                await db.SaveChangesAsync();
            }
        }


        [Fact]
        public async Task Release_ValidRequest_ReturnsOkAndUpdatesStock()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テスト用の倉庫・ロケーション・商品・在庫を作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            // 初期状態として5個を引当済みにする
            stock.ReservedQuantity = 5;

            // ★ 在庫をDBに登録する（今回抜けていた処理）
            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var request = new CreateReservationRequest
            {
                ProductId = stock.ProductId,
                LocationId = stock.LocationId,
                Quantity = 3
            };


            try
            {
                var response = await client.PostAsJsonAsync(
                    "/api/Stocks/release", request);

                // HTTPステータスを確認
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                // レスポンス内容を確認
                var json = await response.Content.ReadAsStringAsync();
                using var document = JsonDocument.Parse(json);

                var root = document.RootElement;

                Assert.Equal(
                    2,
                    root.GetProperty("reservedQuantity").GetInt32());

                Assert.Equal(
                    8,
                    root.GetProperty("availableQuantity").GetInt32());

                Assert.Equal(
                    2,
                    root.GetProperty("version").GetInt32());

                // DBの更新内容を確認
                await db.Entry(stock).ReloadAsync();

                Assert.Equal(10, stock.Quantity);
                Assert.Equal(2, stock.ReservedQuantity);
                Assert.Equal(8, stock.AvailableQuantity);
                Assert.Equal(2, stock.Version);

            }
            finally
            {
                // テストで作成したデータだけを削除
                var location = await db.Locations
                    .IgnoreQueryFilters()
                    .SingleAsync(l => l.Id == stock.LocationId);

                var product = await db.Products
                    .IgnoreQueryFilters()
                    .SingleAsync(p => p.Id == stock.ProductId);

                var warehouse = await db.Warehouses
                    .IgnoreQueryFilters()
                    .SingleAsync(w => w.Id == location.WarehouseId);

                db.Stocks.Remove(stock);
                db.Products.Remove(product);
                db.Locations.Remove(location);
                db.Warehouses.Remove(warehouse);

                await db.SaveChangesAsync();
            }
        }

        [Fact]
        public async Task Release_InsufficientReservation_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テスト用の倉庫・ロケーション・商品・在庫を作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            // 初期状態として5個を引当済みにする
            stock.ReservedQuantity = 5;

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            // Reserve APIを呼び出す
            var request = new CreateReservationRequest
            {
                ProductId = stock.ProductId,
                LocationId = stock.LocationId,
                Quantity = 6
            };

            try
            {
                // 在庫数量を超える引当を要求
                var response = await client.PostAsJsonAsync(
                    "/api/Stocks/release", request);

                // 409 Conflictが返ることを確認
                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

                // エラーコードを確認
                var json = await response.Content.ReadAsStringAsync();
                using var document = JsonDocument.Parse(json);

                var root = document.RootElement;

                Assert.Equal(
                   "INSUFFICIENT_RESERVATION",
                   root.GetProperty("code").GetString());

                // DBの在庫が変更されていないことを確認
                await db.Entry(stock).ReloadAsync();

                Assert.Equal(10, stock.Quantity);
                Assert.Equal(5, stock.ReservedQuantity);
                Assert.Equal(5, stock.AvailableQuantity);
                Assert.Equal(1, stock.Version);
            }
            finally
            {
                // テストで作成したデータだけを削除
                var location = await db.Locations
                    .IgnoreQueryFilters()
                    .SingleAsync(l => l.Id == stock.LocationId);

                var product = await db.Products
                    .IgnoreQueryFilters()
                    .SingleAsync(p => p.Id == stock.ProductId);

                var warehouse = await db.Warehouses
                    .IgnoreQueryFilters()
                    .SingleAsync(w => w.Id == location.WarehouseId);

                db.Stocks.Remove(stock);
                db.Products.Remove(product);
                db.Locations.Remove(location);
                db.Warehouses.Remove(warehouse);

                await db.SaveChangesAsync();
            }
        }

        [Fact]
        public async Task Reserve_StocktakeInProgress_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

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

                // 棚卸中に在庫引当を要求
                var request = new CreateReservationRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    Quantity = 3
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Stocks/reserve", request);

                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "STOCKTAKE_IN_PROGRESS",
                    json.GetProperty("code").GetString());

                // 在庫が変更されていないことを確認
                await db.Entry(stock).ReloadAsync();

                Assert.Equal(10, stock.Quantity);
                Assert.Equal(0, stock.ReservedQuantity);
                Assert.Equal(1, stock.Version);
            }
            finally
            {
                // 棚卸明細を削除
                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);
                db.Stocktakes.Remove(stocktake);

                await db.SaveChangesAsync();

                // 在庫・商品・ロケーション・倉庫を削除
                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }



        [Fact]
        public async Task Release_StocktakeInProgress_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            // 初期状態として5個を引当済みにする
            stock.ReservedQuantity = 5;

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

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

                // 棚卸中に引当解除を要求
                var request = new CreateReservationRequest
                {
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    Quantity = 3
                };

                var response = await client.PostAsJsonAsync(
                    "/api/Stocks/release", request);

                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

                var json = await response.Content.ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "STOCKTAKE_IN_PROGRESS",
                    json.GetProperty("code").GetString());

                // 在庫・引当数量が変更されていないことを確認
                await db.Entry(stock).ReloadAsync();

                Assert.Equal(10, stock.Quantity);
                Assert.Equal(5, stock.ReservedQuantity);
                Assert.Equal(5, stock.AvailableQuantity);
                Assert.Equal(1, stock.Version);
            }
            finally
            {
                // 棚卸明細を削除
                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);
                db.Stocktakes.Remove(stocktake);

                await db.SaveChangesAsync();

                // 在庫・商品・ロケーション・倉庫を削除
                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }

    }
}
