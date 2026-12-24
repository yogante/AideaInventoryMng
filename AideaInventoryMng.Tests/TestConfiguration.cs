using System;
using System.Collections.Generic;
using System.Text;
using Castle.Core.Configuration;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AideaInventoryMng.Tests
{
    public static class TestConfiguration
    {
        private static IConfigurationRoot BuildConfiguration()
        {
            return new ConfigurationBuilder()
                 .AddUserSecrets(typeof(TestConfiguration).Assembly)
                 .AddEnvironmentVariables()
                .Build();
        }

        public static string GetConnectionString()
        {
            var configuration = BuildConfiguration();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "テストDBの接続文字列が設定されていません。");
            }

            var connectionInfo =
                new NpgsqlConnectionStringBuilder(connectionString);

            if (connectionInfo.Database != "aidea_inventory_test_db")
            {
                throw new InvalidOperationException(
                    "テストDB以外への接続は禁止されています。");
            }

            return connectionString;
        }

        public static string? GetOptionalSetting(string key)
        {
            return BuildConfiguration()[key];
        }

        public static string GetRequiredSetting(string key)
        {
            var value = BuildConfiguration()[key];

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(
                    $"テスト設定 '{key}' が設定されていません。");
            }

            return value;
        }
    }
}

