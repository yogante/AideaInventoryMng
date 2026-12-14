using System;
using System.Collections.Generic;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using AideaInventoryMng.Data;
using AideaInventoryMng.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AideaInventoryMng.Tests.Integration
{
    public class StockCheckConstraintTests
    {
        [Fact]
        public async Task Stock_NegativeQuantity_IsRejectedByDb()
        {
            //Arrange
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockCheckConstraintTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            await using var db = new ApplicationDbContext(options);

            // テストデータをトランザクション内で準備
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            var warehouse = new Warehouse
            {
                Name = "テスト倉庫",
                Code = "T" + Guid.NewGuid().ToString("N")[..19]
            };

            db.Warehouses.Add(warehouse);
            await db.SaveChangesAsync();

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

            // Act
            var stock = new Stock
            {
                ProductId = product.Id,
                LocationId = location.Id,
                Quantity = -1,
                ReservedQuantity = 0
            };

            db.Stocks.Add(stock);

            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                ()=> db.SaveChangesAsync());

            //Assert
            var postgresException =
                Assert.IsType<PostgresException>(exception.InnerException);

            Assert.Equal(
                "ck_stocks_quantity",
                postgresException.ConstraintName);


        }
        [Fact]
        public async Task Stock_NegativeReservedQuantity_IsRejectedByDb()
        {
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockCheckConstraintTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            await using var db = new ApplicationDbContext(options);
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            // 正常な在庫データを準備
            var stock = await CreateValidStockAsync(db);
            stock.ReservedQuantity = -1;

            db.Stocks.Add(stock);

            // Act
            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => db.SaveChangesAsync());

            // Assert
            var postgresException =
                Assert.IsType<PostgresException>(exception.InnerException);

            Assert.Equal(
                "ck_stocks_reserved_quantity",
                postgresException.ConstraintName);
        }

        [Fact]
        public async Task Stock_ReservedQuantityGreaterThanQuantity_IsRejectedByDb()
        {
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockCheckConstraintTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            await using var db = new ApplicationDbContext(options);
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            // 正常な在庫データを準備
            var stock = await CreateValidStockAsync(db);
            stock.ReservedQuantity = 11;

            db.Stocks.Add(stock);

            // Act
            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => db.SaveChangesAsync());

            // Assert
            var postgresException =
                Assert.IsType<PostgresException>(exception.InnerException);

            Assert.Equal(
                "ck_stocks_reserved_lte_quantity",
                postgresException.ConstraintName);
        }


        [Fact]
        public async Task Stock_InvalidVersion_IsRejectedByDb()
        {
            // Arrange
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockCheckConstraintTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            await using var db = new ApplicationDbContext(options);
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            // 倉庫・保管場所・商品を準備
            var stock = await CreateValidStockAsync(db);

            // Act
            // SQLでversion=0を明示してDB制約を検証
            var exception = await Assert.ThrowsAsync<PostgresException>(
                () => db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO stocks
                (product_id, location_id, quantity,
                 reserved_quantity, version, created_at, updated_at)
                VALUES
                ({stock.ProductId}, {stock.LocationId}, 10,
                 0, 0, NOW(), NOW())
                "));

            // Assert
            Assert.Equal(
                PostgresErrorCodes.CheckViolation,
                exception.SqlState);

            Assert.Equal(
                "ck_stocks_version",
                exception.ConstraintName);
        }



        [Fact]
        public async Task Stock_DuplicateProductAndLocation_IsRejectedByDb()
        {
            // Arrange
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockCheckConstraintTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
               .UseNpgsql(connectionString)
               .Options;

            await using var db = new ApplicationDbContext(options);
            
            // テストデータをトランザクション内で準備
            await using var transaction =
                await db.Database.BeginTransactionAsync();
            
            // 正常な在庫データを準備
            var stock = await CreateValidStockAsync(db);

            // 1回目：在庫を登録する
            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            // 2回目：同じ商品・同じ保管場所で在庫を登録する

            var duplicateStock = new Stock
            {
                ProductId = stock.ProductId,
                LocationId = stock.LocationId,
                Quantity = 5,
                ReservedQuantity = 0,
                Version = 1
            };

            db.Stocks.Add(duplicateStock);

            // Act
            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => db.SaveChangesAsync());

            //Assert
            var postgresException = 
                Assert.IsType<PostgresException>(exception.InnerException);

            Assert.Equal(
                PostgresErrorCodes.UniqueViolation,
                postgresException.SqlState);

            Assert.Equal("uq_stocks_product_location",
                postgresException.ConstraintName);

        }

        [Fact]
        public async Task Stock_ConcurrentUpdateWithOldVersion_ThrowsConcurrencyException()
        {
            // Arrange
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockCheckConstraintTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            await using var db = new ApplicationDbContext(options);

            // テストデータをトランザクション内で準備
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            // 正常な在庫データを準備
            var stock = await CreateValidStockAsync(db);

            db.Stocks.Add(stock);
            await db.SaveChangesAsync();

            // 2つ目のDbContextを作成し、同じトランザクションを使用する
            var secondOptions =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseNpgsql(db.Database.GetDbConnection())
                    .Options;

            await using var secondDb =
                new ApplicationDbContext(secondOptions);

            await secondDb.Database.UseTransactionAsync(
                transaction.GetDbTransaction());

            // 2つのDbContextで同じ在庫を取得
            var firstStock = await db.Stocks
                .FirstAsync(s => s.Id == stock.Id);

            var secondStock = await secondDb.Stocks
                .FirstAsync(s => s.Id == stock.Id);

            // Act：1つ目のDbContextで更新
            firstStock.Quantity = 11;
            firstStock.Version++;

            await db.SaveChangesAsync();

            // 2つ目は古いVersionのまま更新しようとする
            secondStock.Quantity = 12;
            secondStock.Version++;

            var exception = await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => secondDb.SaveChangesAsync());

            // Assert
            Assert.NotNull(exception);

        }


        private async Task<Stock> CreateValidStockAsync(ApplicationDbContext db)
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

