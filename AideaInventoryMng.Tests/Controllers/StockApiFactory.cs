
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication;
using AideaInventoryMng.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace AideaInventoryMng.Tests.Controllers
{
    public class StockApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;

        public StockApiFactory()
        {
            // User Secretsからローカル用接続情報を取得
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<StockApiFactory>()
                .Build();

            // CIでは環境変数、ローカルではUser Secretsを使用
            _connectionString =
                Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? configuration.GetConnectionString("DefaultConnection")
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

            // テスト専用のサービス設定
            builder.ConfigureTestServices(services =>
            {
                // API側で登録されたDbContextを解除
                services.RemoveAll<ApplicationDbContext>();
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();

                // テストDBを明示的に登録
                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseNpgsql(_connectionString));

                // テスト専用の認証設定
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        TestAuthHandler.SchemeName;

                    options.DefaultChallengeScheme =
                        TestAuthHandler.SchemeName;

                    options.DefaultForbidScheme =
                        TestAuthHandler.SchemeName;
                })
                    .AddScheme<
                        AuthenticationSchemeOptions,
                        TestAuthHandler>(
                        TestAuthHandler.SchemeName,
                        options => { });
            });
        }
    }
}
