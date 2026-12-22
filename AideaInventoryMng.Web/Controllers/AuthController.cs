
using System.Security.Claims;
using AideaInventoryMng.Web.Models.DTO.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AideaInventoryMng.Web.Controllers
{
    [Route("auth")]
    public class AuthController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IHttpClientFactory httpClientFactory,
            ILogger<AuthController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            [FromForm] LoginRequest request)
        {
            _logger.LogInformation("ログイン処理を開始しました。");

            try
            {
                var client =
                    _httpClientFactory.CreateClient("LoginApiClient");

                var response = await client.PostAsJsonAsync(
                    "api/Auth/login",
                    request);

                _logger.LogInformation(
                    "APIログイン応答: StatusCode={StatusCode}",
                    (int)response.StatusCode);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("APIログインに失敗しました。");
                    return Redirect("/login?error=invalid");
                }

                var result =
                    await response.Content.ReadFromJsonAsync<LoginResponse>();

                if (result == null ||
                    string.IsNullOrWhiteSpace(result.AccessToken))
                {
                    _logger.LogWarning(
                        "API応答にアクセストークンがありません。");

                    return Redirect("/login?error=invalid");
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, result.UserName),
                    new Claim(ClaimTypes.GivenName, result.FullName),
                    new Claim("access_token", result.AccessToken)
                };

                foreach (var role in result.Roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, role));
                }

                var identity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme);

                var principal = new ClaimsPrincipal(identity);

                var properties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = result.ExpiresAt
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    properties);

                _logger.LogInformation(
                    "Cookie認証のSignInAsyncが完了しました。");

                return Redirect("/");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "APIへのログイン要求で通信エラーが発生しました。");

                return Redirect("/login?error=api");
            }
        }

        [HttpPost("logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            _logger.LogInformation("ログアウトしました。");

            return Redirect("/login");
        }
    }
}
