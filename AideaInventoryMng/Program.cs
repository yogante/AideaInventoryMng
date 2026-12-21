
using AideaInventoryMng.Data;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace AideaInventoryMng
{
    public partial class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container. Controller登録
            builder.Services.AddControllers();

            // 業務バリデーター
            builder.Services.AddScoped<StockReservationValidator>();
            builder.Services.AddScoped<StockReleaseValidator>();
            builder.Services.AddScoped<StockReceiptValidator>();
            builder.Services.AddScoped<StockIssueValidator>();
            builder.Services.AddScoped<StocktakeAdjustmentValidator>();
            builder.Services.AddScoped<TokenService>();
            builder.Services.AddScoped<UserManagementService>();
            
            // Identity
            builder.Services.AddScoped<IdentityRoleSeeder>();
            builder.Services.AddScoped<IdentityAdminSeeder>();

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            // builder.Services.AddOpenApi();

            // Swaggerの設定
            builder.Services.AddEndpointsApiExplorer();

            // JWT Bearer認証の定義
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWTを入力してください。"

                });

                //JWT 認証をAPI全体に適用
                options.AddSecurityRequirement(document =>
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    });


            });
                

            //PostgreSQL接続設定
            var connectionString =
                builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnectionが設定されていません。");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

            // ASP.NET Core Identity
            builder.Services
                .AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireNonAlphanumeric = true;

                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan =
                        TimeSpan.FromMinutes(15);

                    options.User.RequireUniqueEmail = true;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            // JWT設定
            var jwtKey = builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "JWT署名キーが設定されていません。");

            var issuer = builder.Configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException(
                    "JWT Issuerが設定されていません。");

            var audience = builder.Configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException(
                    "JWT Audienceが設定されていません。");

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme =
                        JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = issuer,

                            ValidateAudience = true,
                            ValidAudience = audience,

                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = new SymmetricSecurityKey(
                                Convert.FromBase64String(jwtKey)),

                            ValidateLifetime = true,
                            ClockSkew = TimeSpan.FromMinutes(1)
                        };
                });

            builder.Services.AddAuthorization();

            var app = builder.Build();

            // Docker環境など、設定で有効にした場合のみDBマイグレーションを実行
            if (builder.Configuration.GetValue<bool>("Database:AutoMigrate"))
            {
                using var migrationScope = app.Services.CreateScope();

                var dbContext = migrationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await dbContext.Database.MigrateAsync();
            }

            // Identityロールの初期登録
            using (var scope = app.Services.CreateScope())
            {
                var seeder = scope.ServiceProvider
                    .GetRequiredService<IdentityRoleSeeder>();

                await seeder.SeedAsync();

                var adminSeeder = scope.ServiceProvider
                    .GetRequiredService<IdentityAdminSeeder>();

                await adminSeeder.SeedAsync();
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                //app.MapOpenApi();
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // app.UseHttpsRedirection();

            // Docker環境では内部HTTP通信を使用する
            if (!app.Environment.IsEnvironment("Docker"))
            {
                app.UseHttpsRedirection();
            }

            // 認証を先に実行
            app.UseAuthentication();

            // 認可を後に実行
            app.UseAuthorization();
            
            app.MapControllers();

            app.Run();

        }
    }
    // WebApplicationFactoryからテストできるようにする
    public partial class Program { }
}
