using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace AideaInventoryMng.Web.Authentication
{
    public class CustomAuthenticationStateProvider
        : AuthenticationStateProvider
    {
        private ClaimsPrincipal _currentUser =
            new ClaimsPrincipal(new ClaimsIdentity());

        public override Task<AuthenticationState>
            GetAuthenticationStateAsync()
        {
            return Task.FromResult(
                new AuthenticationState(_currentUser));
        }

        public void SetAuthenticated(
            string userName,
            string fullName, 
            IEnumerable<string> roles,
            string accessToken)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, userName),
                new Claim(ClaimTypes.GivenName, fullName),
                new Claim("access_token", accessToken)

            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(
                claims,
                authenticationType:"Cookie");

            _currentUser = new ClaimsPrincipal(identity);

            NotifyAuthenticationStateChanged(
                GetAuthenticationStateAsync());
        }

        public void SetAnonymous()
        {
            _currentUser = new ClaimsPrincipal(
                new ClaimsIdentity());

            NotifyAuthenticationStateChanged(
                GetAuthenticationStateAsync());
        }

    }
}
