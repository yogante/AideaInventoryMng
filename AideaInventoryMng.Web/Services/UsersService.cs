using AideaInventoryMng.Web.Models.DTO.Users;

namespace AideaInventoryMng.Web.Services
{
    public class UsersService
    {
        private readonly HttpClient _http;

        public UsersService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<UserResponse>> GetUsersAsync()
        {
            return await _http.GetFromJsonAsync<List<UserResponse>>(
                "api/Users") ?? new List<UserResponse>();
        }

        public async Task<HttpResponseMessage> CreateUserAsync(
            CreateUserRequest request)
        {
            return await _http.PostAsJsonAsync("api/Users", request);
        }

        public async Task<HttpResponseMessage> UpdateUserRoleAsync(
            string id,
            UpdateUserRoleRequest request)
        {
            return await _http.PutAsJsonAsync(
                $"api/Users/{Uri.EscapeDataString(id)}/role", 
                request);
        }

        public async Task<HttpResponseMessage> UpdateUserStatusAsync(
            string id,
            UpdateUserStatusRequest request)
        {
            return await _http.PutAsJsonAsync(
                $"api/Users/{Uri.EscapeDataString(id)}/status",
                request);
        }

    }
}
