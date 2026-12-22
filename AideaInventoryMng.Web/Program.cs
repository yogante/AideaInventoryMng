
using AideaInventoryMng.Web.Components;
using AideaInventoryMng.Web.Services;
using AideaInventoryMng.Web.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace AideaInventoryMng.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 認証・認可サービス
            builder.Services.AddAuthentication(
                CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/login";
                    options.AccessDeniedPath = "/login";
                    options.Cookie.Name = "AideaInventoryMng.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.SecurePolicy =
                        builder.Environment.IsEnvironment("Docker")
                            ? CookieSecurePolicy.SameAsRequest
                            : CookieSecurePolicy.Always;
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;
                });

            builder.Services.AddControllersWithViews();
            builder.Services.AddAuthorization();
            builder.Services.AddCascadingAuthenticationState();
            builder.Services.AddHttpContextAccessor();

            // Cookie認証状態をBlazorに連携
            builder.Services.AddScoped<AuthenticationStateProvider,
                ServerAuthenticationStateProvider>();

            // Razor Components
            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();

            // Web APIとのHTTP通信設定
            var apiBaseUrl = builder.Configuration["WEB_API_BASE_URL"]
                ?? "https://localhost:7139/";

            // ログイン用（JWT認証Handlerなし）
            builder.Services.AddHttpClient("LoginApiClient", client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });

            // 通常のAPI通信（Blazorの認証状態からJWTを付与）
            builder.Services.AddScoped(sp =>
            {
                var authProvider =
                sp.GetRequiredService<AuthenticationStateProvider>();

                var handler = new JwtAuthorizationHandler(authProvider)
                {
                    InnerHandler = new HttpClientHandler()
                };

                return new HttpClient(handler)
                {
                    BaseAddress = new Uri(apiBaseUrl)
                };
            });

            builder.Services.AddScoped<ReservationsService>();
            builder.Services.AddScoped<StocksService>();
            builder.Services.AddScoped<StocktakesService>();
            builder.Services.AddScoped<DashboardService>();
            builder.Services.AddScoped<UsersService>();

            var app = builder.Build();

            app.UseAuthentication();
            app.UseAuthorization();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute(
                "/not-found",
                createScopeForStatusCodePages: true);

            // Docker環境では内部HTTP通信を使用する
            if (!app.Environment.IsEnvironment("Docker"))
            {
                app.UseHttpsRedirection();
            }

            app.UseAntiforgery();

            app.MapControllers();
            app.MapStaticAssets();
            app.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode();

            app.Run();
        }
    }
}
