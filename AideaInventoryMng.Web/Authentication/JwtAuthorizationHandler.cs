using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;

namespace AideaInventoryMng.Web.Authentication
{
    public class JwtAuthorizationHandler : DelegatingHandler
    {
        private readonly AuthenticationStateProvider _authProvider;

        public JwtAuthorizationHandler (
            AuthenticationStateProvider authProvider)
        {
            _authProvider = authProvider;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var authState =
                await _authProvider.GetAuthenticationStateAsync();

            var token = authState.User.FindFirst("access_token")?.Value;
            
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
