using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AideaInventoryMng.Data;
using AideaInventoryMng.Models;
using AideaInventoryMng.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AideaInventoryMng.Tests.Controllers
{
    public class StocktakesControllerTests
    {

        [Fact]
        public async Task CreateStocktake_ValidRequest_ReturnsCreated()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            await using var scope = factory.Services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テスト用の倉庫・ロケーション・商品・在庫を作成
            var stock = await StockTestDataFactory.CreateValidStockAsync(db);

            // ★ 在庫をDBに登録する
            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            long stocktakeId = 0;

            try
            {
                var location = await db.Locations
                    .SingleAsync(l => l.Id == stock.LocationId);

                var request = new
                {
                    warehouseId = location.WarehouseId,
                    stocktakeDate = new DateOnly(2026, 12, 15)
                };

                // 棚卸作成APIを実行
                var response = await client.PostAsJsonAsync(
                    "/api/Stocktakes",
                    request);

                Assert.Equal(HttpStatusCode.Created, response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                stocktakeId = json.GetProperty("id").GetInt64();

                Assert.Equal(
                    location.WarehouseId,
                    json.GetProperty("warehouseId").GetInt64());

                Assert.Equal(
                    "2026-12-15",
                    json.GetProperty("stocktakeDate").GetString());

                Assert.Equal(
                    "DRAFT",
                    json.GetProperty("status").GetString());

                // DBにも登録されていることを確認
                var savedStocktake = await db.Stocktakes
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stocktakeId);

                Assert.Equal("DRAFT", savedStocktake.Status);
                Assert.Equal(
                    new DateOnly(2026, 12, 15),
                    savedStocktake.StocktakeDate);
            }

            finally
            {
                // 古い追跡情報を解除
                db.ChangeTracker.Clear();

                // テストデータを削除
                if (stocktakeId != 0)
                {
                    var lines = await db.StocktakeLines
                        .Where(l => l.StocktakeId == stocktakeId)
                        .ToListAsync();

                    db.StocktakeLines.RemoveRange(lines);
                    await db.SaveChangesAsync();

                    var stocktake = await db.Stocktakes
                        .SingleAsync(s => s.Id == stocktakeId);

                    db.Stocktakes.Remove(stocktake);
                    await db.SaveChangesAsync();
                }

                // 在庫・商品・ロケーション・倉庫を削除
                await StockTestCleanup.CleanupStockAsync(db, stock);
            }


        }

        [Fact]
        public async Task CreateStocktake_InvalidWarehouse_ReturnsNotFound()
        {
            using var factory = new StockApiFactory();
            using var client = factory.CreateClient();

            var request = new
            {
                warehouseId = long.MaxValue,
                stocktakeDate = new DateOnly(2026, 12, 15)
            };

            var response = await client.PostAsJsonAsync(
                "/api/Stocktakes",
                request);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.Equal(
               "NOT_FOUND",
               json.GetProperty("code").GetString());

        }

        [Fact]
        public async Task StartStocktake_ValidRequest_ReturnsOkAndCreatesLines()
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
                var response = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    stocktake.Id,
                    json.GetProperty("id").GetInt64());

                Assert.Equal(
                    "IN_PROGRESS",
                    json.GetProperty("status").GetString());

                // DBの棚卸ステータスを確認
                var savedStocktake = await db.Stocktakes
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stocktake.Id);

                Assert.Equal("IN_PROGRESS", savedStocktake.Status);

                // 棚卸明細が自動作成されたことを確認
                var lines = await db.StocktakeLines
                    .AsNoTracking()
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                Assert.Single(lines);

                Assert.Equal(stock.ProductId, lines[0].ProductId);
                Assert.Equal(stock.LocationId, lines[0].LocationId);
                Assert.Equal(10, lines[0].BookQuantity);
                Assert.Null(lines[0].ActualQuantity);
                Assert.Null(lines[0].DifferenceQuantity);
            }
            finally
            {
                // 棚卸明細を削除
                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);

                // 棚卸データを削除
                db.Stocktakes.Remove(stocktake);

                await db.SaveChangesAsync();

                // 在庫・商品・ロケーション・倉庫を削除
                await StockTestCleanup.CleanupStockAsync(db, stock);

            }



        }


        [Fact]
        public async Task StartStocktake_NoActiveLocations_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            // ロケーションを持たないテスト用倉庫を作成
            var warehouse = new Warehouse
            {
                Name = "棚卸テスト倉庫",
                Code = "T" + Guid.NewGuid().ToString("N")[..19]
            };

            db.Warehouses.Add(warehouse);
            await db.SaveChangesAsync();

            // 棚卸データを作成
            var stocktake = new Stocktake
            {
                WarehouseId = warehouse.Id,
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
                var response = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "NO_ACTIVE_LOCATIONS",
                    json.GetProperty("code").GetString());

                // 棚卸が開始されず、DRAFTのままであることを確認
                var savedStocktake = await db.Stocktakes
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stocktake.Id);

                Assert.Equal("DRAFT", savedStocktake.Status);

                // 棚卸明細が作成されていないことを確認
                var lineCount = await db.StocktakeLines
                    .CountAsync(l => l.StocktakeId == stocktake.Id);

                Assert.Equal(0, lineCount);
            }
            finally
            {
                db.Stocktakes.Remove(stocktake);
                db.Warehouses.Remove(warehouse);

                await db.SaveChangesAsync();
            }
        }



        [Fact]
        public async Task GetStocktake_ValidId_ReturnsDetail()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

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
                // 棚卸を開始して明細を作成
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                // 棚卸詳細を取得
                var response = await client.GetAsync(
                    $"/api/Stocktakes/{stocktake.Id}");

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    stocktake.Id,
                    json.GetProperty("id").GetInt64());

                Assert.Equal(
                    location.WarehouseId,
                    json.GetProperty("warehouseId").GetInt64());

                Assert.Equal(
                    "IN_PROGRESS",
                    json.GetProperty("status").GetString());

                var lines = json.GetProperty("lines");

                Assert.Equal(1, lines.GetArrayLength());

                var line = lines[0];

                Assert.Equal(
                    stock.ProductId,
                    line.GetProperty("productId").GetInt64());

                Assert.Equal(
                    stock.LocationId,
                    line.GetProperty("locationId").GetInt64());

                Assert.Equal(
                    10,
                    line.GetProperty("bookQuantity").GetInt32());

                Assert.Equal(
                    JsonValueKind.Null,
                    line.GetProperty("actualQuantity").ValueKind);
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

                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }


        [Fact]
        public async Task GetStocktake_InvalidId_ReturnsNotFound()
        {
            using var factory = new StockApiFactory();

            var client = factory.CreateClient();

            // 存在しない棚卸IDを指定
            var response = await client.GetAsync(
                "/api/Stocktakes/9223372036854775807");

            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);

            var json = await response.Content
                .ReadFromJsonAsync<JsonElement>();

            Assert.Equal(
                "NOT_FOUND",
                json.GetProperty("code").GetString());
        }


        [Fact]
        public async Task UpdateStocktakeLine_ValidRequest_ReturnsOk()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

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
                // 棚卸開始
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                var line = await db.StocktakeLines
                    .SingleAsync(l => l.StocktakeId == stocktake.Id);

                // 実棚数量を8に更新
                var request = new
                {
                    actualQuantity = 8
                };

                var response = await client.PutAsJsonAsync(
                    $"/api/Stocktakes/{stocktake.Id}/lines/{line.Id}",
                    request);

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(8, json.GetProperty("actualQuantity").GetInt32());
                Assert.Equal(-2, json.GetProperty("differenceQuantity").GetInt32());
                Assert.Equal(10, json.GetProperty("bookQuantity").GetInt32());

                // DBの更新結果も確認
                var savedLine = await db.StocktakeLines
                    .AsNoTracking()
                    .SingleAsync(l => l.Id == line.Id);

                Assert.Equal(8, savedLine.ActualQuantity);
                Assert.Equal(-2, savedLine.DifferenceQuantity);
            }
            finally
            {
                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);
                db.Stocktakes.Remove(stocktake);
                await db.SaveChangesAsync();

                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }


        [Fact]
        public async Task UpdateStocktakeLine_NegativeQuantity_ReturnsBadRequest()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

            var stocktake = new Stocktake
            {
                WarehouseId = location.WarehouseId,
                StocktakeDate = new DateOnly(2026, 12, 15),
                Status = "DRAFT"
            };

            db.Stocktakes.Add(stocktake);
            await db.SaveChangesAsync();

            try
            {
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                var line = await db.StocktakeLines
                    .SingleAsync(l => l.StocktakeId == stocktake.Id);

                var request = new
                {
                    actualQuantity = -1
                };

                var response = await client.PutAsJsonAsync(
                    $"/api/Stocktakes/{stocktake.Id}/lines/{line.Id}",
                    request);

                Assert.Equal(
                    HttpStatusCode.BadRequest,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "INVALID_ACTUAL_QUANTITY",
                    json.GetProperty("code").GetString());

                // DBの値が変更されていないことを確認
                var savedLine = await db.StocktakeLines
                    .AsNoTracking()
                    .SingleAsync(l => l.Id == line.Id);

                Assert.Null(savedLine.ActualQuantity);
                Assert.Null(savedLine.DifferenceQuantity);
            }
            finally
            {
                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);
                db.Stocktakes.Remove(stocktake);
                await db.SaveChangesAsync();

                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }



        [Fact]
        public async Task UpdateStocktakeLine_InvalidStatus_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

            var stocktake = new Stocktake
            {
                WarehouseId = location.WarehouseId,
                StocktakeDate = new DateOnly(2026, 12, 15),
                Status = "DRAFT"
            };

            db.Stocktakes.Add(stocktake);
            await db.SaveChangesAsync();

            try
            {
                // テスト用の棚卸明細を直接作成
                var line = new StocktakeLine
                {
                    StocktakeId = stocktake.Id,
                    ProductId = stock.ProductId,
                    LocationId = stock.LocationId,
                    BookQuantity = stock.Quantity,
                    ActualQuantity = null,
                    DifferenceQuantity = null,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                db.StocktakeLines.Add(line);
                await db.SaveChangesAsync();

                var request = new
                {
                    actualQuantity = 8
                };

                var response = await client.PutAsJsonAsync(
                    $"/api/Stocktakes/{stocktake.Id}/lines/{line.Id}",
                    request);

                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "INVALID_STOCKTAKE_STATUS",
                    json.GetProperty("code").GetString());

                // DBが変更されていないことを確認
                var savedLine = await db.StocktakeLines
                    .AsNoTracking()
                    .SingleAsync(l => l.Id == line.Id);

                Assert.Null(savedLine.ActualQuantity);
                Assert.Null(savedLine.DifferenceQuantity);
            }
            finally
            {
                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);
                db.Stocktakes.Remove(stocktake);
                await db.SaveChangesAsync();

                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }



        [Fact]
        public async Task CompleteStocktake_ValidRequest_ReturnsOkAndUpdatesStock()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

            var stocktake = new Stocktake
            {
                WarehouseId = location.WarehouseId,
                StocktakeDate = new DateOnly(2026, 12, 15),
                Status = "DRAFT"
            };

            db.Stocktakes.Add(stocktake);
            await db.SaveChangesAsync();

            try
            {
                // 棚卸開始
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                var line = await db.StocktakeLines
                    .SingleAsync(l => l.StocktakeId == stocktake.Id);

                // 実棚数量を8に更新
                var updateResponse = await client.PutAsJsonAsync(
                    $"/api/Stocktakes/{stocktake.Id}/lines/{line.Id}",
                    new { actualQuantity = 8 });

                Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

                // 棚卸確定
                var completeResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/complete",
                    null);

                Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

                var responseJson = await completeResponse.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "COMPLETED",
                    responseJson.GetProperty("status").GetString());

                // 在庫数量が8に更新されたことを確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(8, savedStock.Quantity);

                // 棚卸状態がCOMPLETEDになったことを確認
                var savedStocktake = await db.Stocktakes
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stocktake.Id);

                Assert.Equal("COMPLETED", savedStocktake.Status);

                // 在庫移動履歴が登録されたことを確認
                var movement = await db.StockMovements
                    .AsNoTracking()
                    .SingleAsync(m =>
                        m.ProductId == stock.ProductId &&
                        m.LocationId == stock.LocationId &&
                        m.MovementType == "STOCKTAKE_ADJUST");

                Assert.Equal(-2, movement.QuantityChange);
            }
            finally
            {
                // 棚卸明細を削除
                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                db.StocktakeLines.RemoveRange(lines);

                // 棚卸データを削除
                db.Stocktakes.Remove(stocktake);

                await db.SaveChangesAsync();

                // 棚卸確定時に作成された在庫移動履歴を削除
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
        public async Task CompleteStocktake_ActualQuantityNotEntered_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

            var stocktake = new Stocktake
            {
                WarehouseId = location.WarehouseId,
                StocktakeDate = new DateOnly(2026, 12, 15),
                Status = "DRAFT"
            };

            db.Stocktakes.Add(stocktake);
            await db.SaveChangesAsync();

            try
            {
                // 棚卸を開始して明細を作成
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                // 実棚数量を入力せずに確定
                var response = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/complete",
                    null);

                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var json = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "ACTUAL_QUANTITY_NOT_ENTERED",
                    json.GetProperty("code").GetString());

                // 在庫数量が変更されていないことを確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(10, savedStock.Quantity);

                // 棚卸が確定されていないことを確認
                var savedStocktake = await db.Stocktakes
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stocktake.Id);

                Assert.Equal("IN_PROGRESS", savedStocktake.Status);
            }
            finally
            {
                // API側の変更による古い追跡情報を解除
                db.ChangeTracker.Clear();

                var lines = await db.StocktakeLines
                    .Where(l => l.StocktakeId == stocktake.Id)
                    .ToListAsync();

                var savedStocktake = await db.Stocktakes
                    .SingleAsync(s => s.Id == stocktake.Id);

                db.StocktakeLines.RemoveRange(lines);
                db.Stocktakes.Remove(savedStocktake);
                await db.SaveChangesAsync();

                await StockTestCleanup.CleanupStockAsync(db, stock);
            }
        }


        [Fact]
        public async Task CompleteStocktake_StockQuantityChanged_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

            var stocktake = new Stocktake
            {
                WarehouseId = location.WarehouseId,
                StocktakeDate = new DateOnly(2026, 12, 15),
                Status = "DRAFT"
            };

            db.Stocktakes.Add(stocktake);
            await db.SaveChangesAsync();

            try
            {
                // 棚卸開始
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                var line = await db.StocktakeLines
                    .SingleAsync(l => l.StocktakeId == stocktake.Id);

                // 棚卸開始後に在庫数量を10から12へ変更
                stock.Quantity = 12;
                await db.SaveChangesAsync();

                // 実棚数量は帳簿数量と同じ10で登録
                var updateResponse = await client.PutAsJsonAsync(
                    $"/api/Stocktakes/{stocktake.Id}/lines/{line.Id}",
                    new { actualQuantity = 10 });

                Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

                // 棚卸確定
                var completeResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/complete",
                    null);

                Assert.Equal(HttpStatusCode.Conflict, completeResponse.StatusCode);

                var responseJson = await completeResponse.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "STOCK_QUANTITY_CONFLICT",
                    responseJson.GetProperty("code").GetString());

                // 在庫数量は12のまま変更されていないことを確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(12, savedStock.Quantity);

                // 棚卸状態はIN_PROGRESSのままであることを確認
                var savedStocktake = await db.Stocktakes
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stocktake.Id);

                Assert.Equal("IN_PROGRESS", savedStocktake.Status);

            }
            finally
            {
                // 古い追跡情報を解除
                db.ChangeTracker.Clear();

                // 棚卸明細を削除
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

                // 棚卸確定時に作成された在庫移動履歴を削除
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
        public async Task CompleteStocktake_StockQuantityBelowReserved_ReturnsConflict()
        {
            using var factory = new StockApiFactory();
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var client = factory.CreateClient();

            var stock = await StockTestDataFactory
                .CreateValidStockAsync(db);

            // 引当済み数量を5に設定
            stock.ReservedQuantity = 5;

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            var location = await db.Locations
                .SingleAsync(l => l.Id == stock.LocationId);

            var stocktake = new Stocktake
            {
                WarehouseId = location.WarehouseId,
                StocktakeDate = new DateOnly(2026, 12, 15),
                Status = "DRAFT"
            };

            db.Stocktakes.Add(stocktake);
            await db.SaveChangesAsync();

            try
            {
                // 棚卸開始
                var startResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/start",
                    null);

                Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);

                var line = await db.StocktakeLines
                    .SingleAsync(l => l.StocktakeId == stocktake.Id);

                // 実棚数量は3で登録
                var updateResponse = await client.PutAsJsonAsync(
                    $"/api/Stocktakes/{stocktake.Id}/lines/{line.Id}",
                    new { actualQuantity = 3 });

                Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

                // 棚卸確定
                var completeResponse = await client.PostAsync(
                    $"/api/Stocktakes/{stocktake.Id}/complete",
                    null);

                Assert.Equal(HttpStatusCode.Conflict, completeResponse.StatusCode);

                var responseJson = await completeResponse.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Equal(
                    "ACTUAL_QUANTITY_BELOW_RESERVED",
                    responseJson.GetProperty("code").GetString());

                // 在庫数量は10のまま変更されていないことを確認
                var savedStock = await db.Stocks
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stock.Id);

                Assert.Equal(10, savedStock.Quantity);
                Assert.Equal(5, savedStock.ReservedQuantity);

                // 棚卸状態はIN_PROGRESSのままであることを確認
                var savedStocktake = await db.Stocktakes
                    .AsNoTracking()
                    .SingleAsync(s => s.Id == stocktake.Id);

                Assert.Equal("IN_PROGRESS", savedStocktake.Status);

            }
            finally
            {
                // 古い追跡情報を解除
                db.ChangeTracker.Clear();

                // 棚卸明細を削除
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

                // 棚卸確定時に作成された在庫移動履歴を削除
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
