
using AideaInventoryMng.Data;
using AideaInventoryMng.Services;
using Microsoft.EntityFrameworkCore;

namespace AideaInventoryMng
{
    public partial class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container. Controller登録
            builder.Services.AddControllers();

            builder.Services.AddScoped<StockReservationValidator>();
            builder.Services.AddScoped<StockReleaseValidator>();
            builder.Services.AddScoped<StockReceiptValidator>();
            builder.Services.AddScoped<StockIssueValidator>();
            builder.Services.AddScoped<StocktakeAdjustmentValidator>();

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            // builder.Services.AddOpenApi();

            // Swaggerの設定
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            //PostgreSQL接続設定
            var connectionString =
                builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnectionが設定されていません。");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));
 
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                //app.MapOpenApi();
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.MapControllers();

            app.Run();

        }
    }
    // WebApplicationFactoryからテストできるようにする
    public partial class Program { }
}
