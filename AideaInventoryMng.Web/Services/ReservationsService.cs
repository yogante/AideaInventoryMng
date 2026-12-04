using System.Net.Http.Json;
using AideaInventoryMng.Web.Models.DTO.Locations;
using AideaInventoryMng.Web.Models.DTO.Products;
using AideaInventoryMng.Web.Models.DTO.Reservations;
using AideaInventoryMng.Web.Models.DTO.Stocks;
using AideaInventoryMng.Web.Models.DTO.Warehouses;
using Microsoft.AspNetCore.Diagnostics;

namespace AideaInventoryMng.Web.Services
{
    public class ReservationsService
    {
        private readonly HttpClient _http;

        public ReservationsService (HttpClient http)
        {
            _http = http;
        }

        // 在庫引当
        public async Task<StockResponse?> ReserveAsync(
            CreateReservationRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                "api/Stocks/reserve", request);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    $"HTTP {(int)response.StatusCode}: {errorContent}",
                    null,
                    response.StatusCode);
            }

            return await response.Content
                .ReadFromJsonAsync<StockResponse> ();
        }

        // 引当解除
        public async Task<StockResponse?> ReleaseAsync(
            CreateReservationRequest request)
        {
            var response = await _http.PostAsJsonAsync(
                "api/Stocks/release", request);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    $"HTTP {(int)response.StatusCode}: {errorContent}",
                    null,
                    response.StatusCode);
            }

            return await response.Content
                .ReadFromJsonAsync<StockResponse>();
        }

        // 在庫情報取得
        public async Task<StockResponse?> GetStockAsync(
            long productId, long locationId)
        {
            var url = $"api/stocks?productId={productId}&locationId={locationId}";

            return await _http.GetFromJsonAsync<StockResponse>(url);
        }

        // 商品一覧取得
        public async Task<List<ProductResponse>?> GetProductsAsync()
        {
            return await _http.GetFromJsonAsync<List<ProductResponse>>(
                "api/Products");
        }
        // 倉庫一覧取得
        public async Task<List<WarehouseResponse>?> GetWarehousesAsync()
        {
            return await _http.GetFromJsonAsync<List<WarehouseResponse>>(
                "api/warehouses");
        }
        // ロケーション一覧取得
        public async Task<List<LocationResponse>?> GetLocationsAsync()
        {
            return await _http.GetFromJsonAsync<List<LocationResponse>>(
                "api/Locations");
        }

    }
}
