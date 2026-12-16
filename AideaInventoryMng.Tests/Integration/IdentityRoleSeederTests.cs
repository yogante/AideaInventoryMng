using AideaInventoryMng.Data;
using AideaInventoryMng.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;


namespace AideaInventoryMng.Tests.Integration
{
    [Collection("PostgreSQL")]
    public class IdentityRoleSeederTests
    {
        [Fact]
        public async Task SeedAsync_CreatesAdminAndUserRoles_WithoutDuplicates()
        {
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets<PostgreSqlConnectionTests>()
                .Build();
            
            var connectionString = 
                configuration.GetConnectionString("DefaultConnection");

            Assert.False(string.IsNullOrWhiteSpace(connectionString));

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


            // テストDB以外への接続を防止
            Assert.Equal(
                "aidea_inventory_test_db",
                db.Database.GetDbConnection().Database);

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
