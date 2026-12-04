using System.Net.Http.Json;
using AideaInventoryMng.Web.Models.DTO.Stocks;

namespace AideaInventoryMng.Web.Services
{
    public class StocksService
    {
        private readonly HttpClient _http;

        public StocksService(HttpClient http)
        {
            _http = http;
        }

        public async Task<StockListResponse?> GetStockListAsync(
            string? keyword,
            long? warehouseId,
            long? locationId,
            int page,
            int pageSize)
        {
            // URLのクエリパラメータを作成
            var parameters = new List<string>
            {
                $"page={page}",
                $"pageSize={pageSize}"
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                parameters.Add(
                    $"keyword={Uri.EscapeDataString(keyword.Trim())}");
            }

            if (warehouseId.HasValue)
            {
                parameters.Add($"warehouseId={warehouseId.Value}");
            }

            if (locationId.HasValue)
            {
                parameters.Add($"locationId={locationId.Value}");
            }

            var url = $"api/Stocks/list?{string.Join("&", parameters)}";

            return await _http.GetFromJsonAsync<StockListResponse>(url);
                
        }

    }
}
