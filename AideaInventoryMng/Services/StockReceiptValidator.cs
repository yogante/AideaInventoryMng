using AideaInventoryMng.DTO.Receipts;
using AideaInventoryMng.Models;

namespace AideaInventoryMng.Services
{
    public enum StockReceiptResult
    {
        Success,
        InvalidQuantity,
        InvalidState
    }
    public class StockReceiptValidator
    {
        public StockReceiptResult Validate(
            Stock stock,
            int requestedQuantity)
        {
            // ① 入庫数量を確認
            if (requestedQuantity <= 0)
            {
                return StockReceiptResult.InvalidQuantity;
            }

            // ② 現在の在庫データの整合性を確認
            if (stock.Quantity < 0 ||
                stock.ReservedQuantity < 0 ||
                stock.AvailableQuantity < 0)
            {
                return StockReceiptResult.InvalidState;
            }

            // ③ 入庫後の在庫数量が上限を超えないか確認
            if ((long)stock.Quantity + requestedQuantity > int.MaxValue)
            {
                return StockReceiptResult.InvalidState;
            }

            return StockReceiptResult.Success;

        }
    }
}
