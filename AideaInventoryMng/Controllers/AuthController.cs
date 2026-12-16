using System.ComponentModel.DataAnnotations;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AideaInventoryMng.Controllers
{
    [AllowAnonymous]
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly TokenService _tokenService;
        private readonly IConfiguration _configuration;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            TokenService tokenService,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _configuration = configuration;
        }

        public record LoginRequest(
            [param: Required, EmailAddress]
            string Email,

            [param: Required]
            string Password);

        public record LoginResponse(
            string AccessToken,
            DateTime ExpiresAt,
            string UserName,
            string FullName,
            IList<string> Roles);

        /// <summary>
        /// ログインしてJWTを発行する
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login (
            [FromBody] LoginRequest request)
        {
            // メールアドレスからユーザーを検索
            var user = await _userManager.FindByEmailAsync(request.Email);

            // ユーザーが存在しない場合
            if (user == null)
            {
                return Unauthorized(new
                {
                    message = "メールアドレスまたはパスワードが正しくありません。"
                });
            }

            // 無効化されたアカウントはログイン不可
            if (!user.IsActive)
            {
                return Unauthorized(new
                {
                    message = "メールアドレスまたはパスワードが正しくありません。"
                });
            }

            // Identityによるパスワード検証とロックアウト管理
            var result = await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                return Unauthorized(new
                {
                    message = "メールアドレスまたはパスワードが正しくありません。"
                });
            }

            // ユーザーのロールを取得
            var roles = await _userManager.GetRolesAsync(user);

            //JWT発行
            var accessToken = _tokenService.GenerateToken(user,roles);

            var expirationMinutes =
                _configuration.GetValue<int>(
                    "Jwt:ExpirationMinutes",
                    30);

            var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);

            return Ok(new LoginResponse(
                AccessToken : accessToken,
                ExpiresAt : expiresAt ,
                UserName : user.UserName ?? string.Empty,
                FullName : user.FullName ?? string.Empty,
                Roles :roles));

        }

    }
}
