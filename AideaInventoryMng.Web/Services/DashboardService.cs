using AideaInventoryMng.Web.Models.DTO.Dashboard;

namespace AideaInventoryMng.Web.Services
{
    public class DashboardService
    {
        private readonly HttpClient _http;

        public DashboardService(HttpClient http)
        {
            _http = http;
        }

        public async Task<DashboardResponse?> GetDashboardAsync()
        {
            return await _http.GetFromJsonAsync<DashboardResponse>(
                "api/Dashboard");
        }
    }
}
