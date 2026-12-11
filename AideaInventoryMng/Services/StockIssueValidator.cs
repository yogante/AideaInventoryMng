using AideaInventoryMng.Models;

namespace AideaInventoryMng.Services
{
    public enum StockIssueResult
    {
        Success,
        InvalidQuantity,
        InvalidState,
        InsufficientStock
    }
    public class StockIssueValidator
    {
        public StockIssueResult Validate(
            Stock stock,
            int requestedQuantity)
        {
            // ① 出庫数量を確認
            if (requestedQuantity <= 0)
            {
                return StockIssueResult.InvalidQuantity;
            }

            // ② 現在の在庫データの整合性を確認
            if (stock.Quantity < 0 ||
                stock.ReservedQuantity < 0 ||
                stock.AvailableQuantity < 0)
            {
                return StockIssueResult.InvalidState;
            }

            // ③ 出庫数量が引当可能数量を超えていないか確認
            if (requestedQuantity > stock.AvailableQuantity)
            {
                return StockIssueResult.InsufficientStock;
            }

            return StockIssueResult.Success;
        }
    }
}
