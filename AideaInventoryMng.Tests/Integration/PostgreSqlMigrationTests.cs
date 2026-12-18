using System;
using AideaInventoryMng.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AideaInventoryMng.Tests.Integration
{
    [Collection("PostgreSQL")]
    public class PostgreSqlMigrationTests
    {
        [Fact]
        public async Task PostgreSQL_TestDbCanApplyMigrations()
        {
            //Arrange
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<PostgreSqlMigrationTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "テストDBの接続文字列が設定されていません。");
            }

            // テストDB以外への接続を防止
            var connectionInfo =
                new NpgsqlConnectionStringBuilder(connectionString);

            Assert.Equal(
                "aidea_inventory_test_db",
                connectionInfo.Database);

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            // act
            await using var db = new ApplicationDbContext(options);

            await db.Database.MigrateAsync();

            var appliedMigrations = 
                await db.Database.GetAppliedMigrationsAsync();

            //Assert
            Assert.NotEmpty(appliedMigrations);

            Assert.Contains(
                "20261106083933_InitialCreate",
                appliedMigrations);

            Assert.Contains(
                "20261216014216_AddIdentityTables",
                appliedMigrations);

        }
    }
}
