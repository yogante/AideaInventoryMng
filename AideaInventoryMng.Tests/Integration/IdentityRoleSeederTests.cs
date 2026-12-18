using AideaInventoryMng.Data;
using AideaInventoryMng.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;


namespace AideaInventoryMng.Tests.Integration
{
    [Collection("PostgreSQL")]
    public class IdentityRoleSeederTests
    {
        [Fact]
        public async Task SeedAsync_CreatesAdminAndUserRoles_WithoutDuplicates()
        {
            // テストプロジェクトのUser Secretsから接続情報を取得
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<IdentityRoleSeederTests>()
                .Build();

            var connectionString =
                configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "テストDBの接続文字列が設定されていません。");
            }

            // DB接続前に接続先を検証
            var connectionInfo =
                new NpgsqlConnectionStringBuilder(connectionString);

            if (connectionInfo.Database != "aidea_inventory_test_db")
            {
                throw new InvalidOperationException(
                    "テストではaidea_inventory_test_dbのみ使用できます。");
            }

            var services = new ServiceCollection();

            services.AddLogging();

            services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.AddScoped<IdentityRoleSeeder>();

            using var serviceProvider = services.BuildServiceProvider();

            await using var scope =
                serviceProvider.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // テストDBにマイグレーションを適用
            await db.Database.MigrateAsync();

            var seeder = scope.ServiceProvider
                .GetRequiredService<IdentityRoleSeeder>();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            // Act：1回目
            await seeder.SeedAsync();

            // Assert：ロールが作成されている
            Assert.True(
                await roleManager.RoleExistsAsync("Admin"));

            Assert.True(
                await roleManager.RoleExistsAsync("User"));

            // Act：2回目
            await seeder.SeedAsync();

            // Assert：重複していない
            var roleCount = await roleManager.Roles.CountAsync(
                role => role.Name == "Admin" ||
                role.Name == "User");

            Assert.Equal(2, roleCount);


        }
    }
}
