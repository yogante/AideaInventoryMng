using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;

namespace AideaInventoryMng.Tests.Services
{
    public class StockReservationValidatorTests
    {
        [Theory]
        [InlineData(100, 20, 50, StockReservationResult.Success)]
        [InlineData(100, 20, 80, StockReservationResult.Success)]
        [InlineData(100, 20, 81, StockReservationResult.InsufficientStock)]
        [InlineData(10, 15, 1, StockReservationResult.InvalidState)]
        [InlineData(10, 10, 1, StockReservationResult.InsufficientStock)]
        public void Validate_ReturnsExpectedResult(
            int quantity,
            int reservedQuantity,
            int requestedQuantity,
            StockReservationResult expected)
        {
            //Arrange
            var stock = new Stock
            {
                Quantity = quantity,
                ReservedQuantity = reservedQuantity
            };

            var validator = new StockReservationValidator();

            // Act：引当可否を判定
            var result = validator.Validate(stock, requestedQuantity);

            // Assert：期待した結果と一致するか確認
            Assert.Equal(expected, result);
        }
    }
}
