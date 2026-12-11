using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;

namespace AideaInventoryMng.Tests.Services
{
    public class StocktakeAdjustmentValidatorTests
    {
        [Theory]
        [InlineData(10, 2, 10, 8, StocktakeAdjustmentResult.Success)]
        [InlineData(10, 2, 10, 1, StocktakeAdjustmentResult.ActualQuantityBelowReserved)]
        [InlineData(8, 2, 10, 8, StocktakeAdjustmentResult.StockQuantityConflict)]
        [InlineData(10, 2, 10, -1, StocktakeAdjustmentResult.InvalidQuantity)]
        [InlineData(10, 11, 10, 10, StocktakeAdjustmentResult.InvalidState)]
        [InlineData(10, 2, -1, 8, StocktakeAdjustmentResult.InvalidQuantity)]
        public void Validate_ReturnsExpectedResult(
           int quantity,
           int reservedQuantity,
           int bookQuantity,
           int actualQuantity,
           StocktakeAdjustmentResult expected)
        {
            //Arrange
            var stock = new Stock
            {
                Quantity = quantity,
                ReservedQuantity = reservedQuantity
            };

            var validator = new StocktakeAdjustmentValidator();

            //Act 
            var result = validator.Validate(
                stock,
                bookQuantity,
                actualQuantity);

            // Assert 
            Assert.Equal(expected, result);
        }
    }
}
