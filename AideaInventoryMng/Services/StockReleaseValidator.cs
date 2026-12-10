using AideaInventoryMng.Models;

namespace AideaInventoryMng.Services
{
    public enum StockReleaseResult
    {
        Success,
        InvalidState,
        InvalidQuantity,
        InsufficientReservation
    }

    public class StockReleaseValidator
    {
        public StockReleaseResult Validate(
            Stock stock,
            int requestedQuantity)
        {
            // ① 在庫データの整合性を確認
            if (stock.ReservedQuantity < 0 ||
                stock.AvailableQuantity < 0)
            {
                return StockReleaseResult.InvalidState;
            }

            // ② 解除数量が正しいか確認
            if (requestedQuantity <= 0)
            {
                return StockReleaseResult.InvalidQuantity;                
            }

            // ③ 解除数量が引当済み数量を超えていないか確認
            if (requestedQuantity > stock.ReservedQuantity)
            {
                return StockReleaseResult.InsufficientReservation;
            }

            return StockReleaseResult.Success;
        }

    }
}
