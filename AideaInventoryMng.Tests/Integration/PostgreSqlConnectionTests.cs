using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AideaInventoryMng.Tests.Integration
{
    public class PostgreSqlConnectionTests
    {
        [Fact]
        public async Task PostgreSQL_TestDb_CanConnect()
        {
            //Arrange
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<PostgreSqlConnectionTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

            //Act
            await using var connection = new NpgsqlConnection(connectionString);

            await connection.OpenAsync();

            //Assert
            Assert.Equal(
                "aidea_inventory_test_db",
                connection.Database);
        }

    }
}
