using System.Net.Http.Json;
using AideaInventoryMng.Web.Models.DTO.Stocktakes;

namespace AideaInventoryMng.Web.Services
{
    public class StocktakesService
    {
        private readonly HttpClient _http;

        public StocktakesService(HttpClient http)
        {
            _http = http;
        }

        public async Task<StocktakeListResponse?> GetStocktakeListAsync(
            long? warehouseId,
            string? status,
            int page,
            int pageSize)
        {
            // クエリパラメータを作成
            var parameters = new List<string>
            {
                $"page={page}",
                $"pageSize={pageSize}"
            };

            if (warehouseId.HasValue)
            {
                parameters.Add($"warehouseId={warehouseId.Value}");
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                parameters.Add(
                    $"status={Uri.EscapeDataString(status)}");
            }

            var url = $"api/Stocktakes?{string.Join("&", parameters)}";

            return await _http.GetFromJsonAsync<StocktakeListResponse>(url);

        }

        public async Task<StocktakeResponse?> CreateStocktakeAsync(
            CreateStocktakeRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                "api/stocktakes", request);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<StocktakeResponse>();
        }

    }
}
