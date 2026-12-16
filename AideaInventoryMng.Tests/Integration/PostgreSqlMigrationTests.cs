using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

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

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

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
