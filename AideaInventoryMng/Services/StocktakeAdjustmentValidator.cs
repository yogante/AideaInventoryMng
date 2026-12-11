using AideaInventoryMng.Models;

namespace AideaInventoryMng.Services
{
    public enum StocktakeAdjustmentResult
    {
        Success,
        InvalidState,
        InvalidQuantity,
        StockQuantityConflict,
        ActualQuantityBelowReserved

    }
    public class StocktakeAdjustmentValidator
    {
        public StocktakeAdjustmentResult Validate(
         Stock stock,
         int bookQuantity,
         int actualQuantity)
        {
            // ① 現在の在庫データの整合性を確認
            if (stock.Quantity < 0 ||
                stock.ReservedQuantity < 0 ||
                stock.AvailableQuantity < 0)
            {
                return StocktakeAdjustmentResult.InvalidState;
            }

            // ② 帳簿数量と実棚数量を確認
            if (bookQuantity < 0 || actualQuantity < 0)
            {
                return StocktakeAdjustmentResult.InvalidQuantity;
            }
            
            // ③ 棚卸開始時から在庫数量が変更されていないか確認
            if (stock.Quantity != bookQuantity)
            {
                return StocktakeAdjustmentResult.StockQuantityConflict;
            }

            // ④ 実棚数量が引当数量を下回っていないか確認
            if (actualQuantity < stock.ReservedQuantity)
            {
                return StocktakeAdjustmentResult.ActualQuantityBelowReserved;
            }

            return StocktakeAdjustmentResult.Success;


        }



    }
}
