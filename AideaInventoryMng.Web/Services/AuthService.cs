using AideaInventoryMng.Web.Authentication;
using AideaInventoryMng.Web.Models.DTO.Auth;
using System.Net.Http.Headers;

namespace AideaInventoryMng.Web.Services
{
    public class AuthService
    {
        private readonly HttpClient _httpClient;
        private readonly CustomAuthenticationStateProvider _authProvider;

        public AuthService(
             HttpClient httpClient,
             CustomAuthenticationStateProvider authProvider)
        {
            _authProvider = authProvider;
            _httpClient = httpClient;
        }

        public async Task<string?> LoginAsync(
            string email,
            string password)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                   "api/Auth/login",
                   new LoginRequest
                   {
                       Email = email,
                       Password = password
                   });

                if (!response.IsSuccessStatusCode)
                {
                    return "メールアドレスまたはパスワードが正しくありません。";
                }

                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

                if (result == null ||
                    string.IsNullOrWhiteSpace(result.AccessToken))
                {
                    return "ログイン応答を正しく取得できませんでした。";
                }

                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        result.AccessToken);

                _authProvider.SetAuthenticated(
                    result.UserName,
                    result.FullName,
                    result.Roles ?? Array.Empty<string>());

                return null;
            }
            catch (HttpRequestException)
            {
                return "APIに接続できません。APIが起動しているか確認してください。";
            }
            catch (TaskCanceledException)
            {
                return "APIとの通信がタイムアウトしました。";
            }

        }

        public void Logout()
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
            _authProvider.SetAnonymous();
        }

    }
}
