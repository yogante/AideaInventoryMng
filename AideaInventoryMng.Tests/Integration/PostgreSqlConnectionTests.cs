using System;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AideaInventoryMng.Tests.Integration
{
    public class PostgreSqlConnectionTests
    {
        [Fact]
        public async Task PostgreSQL_TestDb_CanConnect()
        {
            var connectionString = TestConfiguration.GetConnectionString();

            // テストDB以外への接続を防止
            var connectionInfo =
                new NpgsqlConnectionStringBuilder(connectionString);

            Assert.Equal(
                "aidea_inventory_test_db",
                connectionInfo.Database);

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
