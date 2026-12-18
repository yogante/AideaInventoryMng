using AideaInventoryMng.Web.Components;
using AideaInventoryMng.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using AideaInventoryMng.Web.Authentication;

namespace AideaInventoryMng.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 認証・認可サービス
            builder.Services.AddAuthentication(
                Microsoft.AspNetCore.Authentication.Cookies
                    .CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/login";
                    options.AccessDeniedPath = "/login";
                });

            builder.Services.AddAuthorizationCore();
            builder.Services.AddCascadingAuthenticationState();

            // 認証状態管理
            builder.Services.AddScoped<CustomAuthenticationStateProvider>();

            builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
            sp.GetRequiredService<CustomAuthenticationStateProvider>());

            builder.Services.AddScoped<AuthService>();

            // Add services to the container.
            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();           
            // Web APIとのHTTP通信設定
            builder.Services.AddScoped(sp => new HttpClient
            {
                BaseAddress = new Uri("https://localhost:7139/")
            });

            builder.Services.AddScoped<ReservationsService>();
            builder.Services.AddScoped<StocksService>();
            builder.Services.AddScoped<StocktakesService>();
            builder.Services.AddScoped<DashboardService>();

            var app = builder.Build();

            app.UseAuthentication();

            app.UseAuthorization();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
            app.UseHttpsRedirection();

            app.UseAntiforgery();

            app.MapStaticAssets();
            app.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode();

            app.Run();
        }
    }
}
