using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.Data;
using Microsoft.Extensions.DependencyInjection;

namespace AideaInventoryMng.Tests.Controllers
{
    public class StocksControllerTests
    {
        [Fact]
        public async Task ApiFactory_CanConnectToTestDatabase()
        {
            // APIをテスト用Webサーバーとして起動
            using var factory = new StockApiFactory();

            // APIのサービスコンテナからDBコンテキストを取得
            using var scope = factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テストDBへの接続を確認
            var canConnect = await db.Database.CanConnectAsync();

            Assert.True(canConnect);




        }
    }
}
