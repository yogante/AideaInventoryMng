using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AideaInventoryMng.Models;
using Microsoft.IdentityModel.Tokens;

namespace AideaInventoryMng.Services
{
    public class TokenService
    {
        private readonly IConfiguration _configuration;

        public TokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(
            ApplicationUser user, 
            IEnumerable<string> roles)
        {
            var jwtKey = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "JWT署名キーが設定されていません。");

            var issuer = _configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException(
                    "JWT Issuerが設定されていません。");
            
            var audience = _configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException(
                    "JWT Audienceが設定されていません。");

            var expirationMinutes = _configuration.GetValue<int>(
                "Jwt:ExpirationMinutes", 30);

            if (expirationMinutes <= 0)
            {
                throw new InvalidOperationException(
                    "JWT有効期限の設定が不正です。");
            }

            var keyBytes = Convert.FromBase64String(jwtKey);

            if(keyBytes.Length < 32)
            {
                throw new InvalidOperationException(
                    "JWT署名キーは32バイト以上必要です。");
            }

            var securityKey = new SymmetricSecurityKey(keyBytes);

            var credentials = new SigningCredentials(
                    securityKey, 
                    SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim> {
                 new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(
                    ClaimTypes.Name,
                    user.UserName ?? string.Empty),
                new Claim(
                    ClaimTypes.Email,
                    user.Email ?? string.Empty),
                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString())
            };

            foreach (var role in roles.Distinct())
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var now = DateTime.UtcNow;

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: now,
                expires: now.AddMinutes(expirationMinutes),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
