using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AideaInventoryMng.Tests.Controllers
{
    public class StockApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;

        public StockApiFactory()
        {
            // テストプロジェクトのUser Secretsから接続情報を取得
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockApiFactory>()
                .Build();

            _connectionString =
                configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "テストDBの接続文字列が設定されていません。");

            // 誤って開発DBに接続しないための安全確認
            var connectionInfo =
                new NpgsqlConnectionStringBuilder(_connectionString);

            if (connectionInfo.Database != "aidea_inventory_test_db")
            {
                throw new InvalidOperationException(
                    "APIテストではaidea_inventory_test_dbのみ使用できます。");
            }

        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // API起動時の接続先をテストDBに上書き
            builder.ConfigureAppConfiguration((context, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] =
                        _connectionString
                    });
            });
        }
    }
}
