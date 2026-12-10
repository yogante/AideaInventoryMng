using AideaInventoryMng.Models;

namespace AideaInventoryMng.Services
{
    public enum StockReservationResult
    {
        Success,
        InvalidState,
        InsufficientStock
    }


    public class StockReservationValidator
    {
        public StockReservationResult Validate(
            Stock stock,
            int requestedQuantity)
        {
            // 引当可能数量を取得
            var availableQuantity = stock.AvailableQuantity;

            // 在庫の整合性確認
            if (availableQuantity <0)
            {
                return StockReservationResult.InvalidState;
            }

            if (requestedQuantity > availableQuantity)
            {
                return StockReservationResult.InsufficientStock;
            }

            return StockReservationResult.Success;
        }



    }
}
