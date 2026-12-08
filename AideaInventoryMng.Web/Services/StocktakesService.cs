using System.Net.Http.Json;
using AideaInventoryMng.Web.Models.DTO.Stocktakes;
using Microsoft.AspNetCore.Http.HttpResults;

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
                "api/Stocktakes", request);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<StocktakeResponse>();
        }

        // 棚卸詳細取得
        public async Task<StocktakeDetailResponse?> GetStocktakeDetailAsync(
        long id) 
        { 
            return await _http.GetFromJsonAsync<StocktakeDetailResponse>(
                $"api/Stocktakes/{id}"); 
        }  
        //棚卸開始
        public async Task<StocktakeResponse?> StartStocktakeAsync(
            long id) 
        {
            var response = await _http.PostAsync(
                $"api/Stocktakes/{id}/start", null);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<StocktakeResponse>();
        }
        
        //実棚数量更新
        public async Task<StocktakeLineResponse?> UpdateStocktakeLineAsync(
            long stocktakeId,
            long lineId,
            UpdateStocktakeLineRequest request) 
        {
            var response = await _http.PutAsJsonAsync(
                $"api/Stocktakes/{stocktakeId}/lines/{lineId}", 
                request);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<StocktakeLineResponse>();
        }

        ////棚卸確定
        //public async Task<StocktakeResponse?> CompleteStocktakeAsync(long id) 
        //{
        //    var response = await _http.PostAsync(
        //        $"api/Stocktakes/{id}/complete", null);

        //    response.EnsureSuccessStatusCode();

        //    return await response.Content.ReadFromJsonAsync<StocktakeResponse>();
        //}

        // 棚卸確定
        public async Task<StocktakeResponse?> CompleteStocktakeAsync(long id)
        {
            var response = await _http.PostAsync(
                $"api/Stocktakes/{id}/complete", null);

            // APIから返されたエラー内容を取得
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"HTTP {(int)response.StatusCode} ({response.StatusCode})：" +
                    responseBody);
            }

            return System.Text.Json.JsonSerializer.Deserialize<StocktakeResponse>(
                responseBody,
                new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
        }

        //棚卸キャンセル
        public async Task<StocktakeResponse?> CancelStocktakeAsync(long id) 
        { 
            var response = await _http.PostAsync(
                $"api/Stocktakes/{id}/cancel", null);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<StocktakeResponse>();

        }

    }
}
