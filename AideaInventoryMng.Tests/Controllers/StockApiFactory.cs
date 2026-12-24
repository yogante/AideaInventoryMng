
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

namespace AideaInventoryMng.Tests.Controllers
{
    public class StockApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;

        public StockApiFactory()
        {
            _connectionString = TestConfiguration.GetConnectionString();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // API起動時の接続先をテストDBに上書き
            builder.ConfigureAppConfiguration((context, configBuilder) =>
            {
                var testSettings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                            _connectionString
                };

                // CIでは環境変数、ローカルではUser Secretsを使用。
                // 未設定ならAPI本来のappsettings.json等の設定を利用する。
                AddJwtSetting(testSettings, "Jwt:Key");
                AddJwtSetting(testSettings, "Jwt:Issuer");
                AddJwtSetting(testSettings, "Jwt:Audience");
                AddJwtSetting(testSettings, "Jwt:ExpirationMinutes");

                configBuilder.AddInMemoryCollection(testSettings);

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

        private static void AddJwtSetting(
            Dictionary<string, string?> settings,
            string key)
        {
            var value = TestConfiguration.GetOptionalSetting(key);

            if (!string.IsNullOrWhiteSpace(value))
            {
                settings[key] = value;
            }
        }
    }
}
