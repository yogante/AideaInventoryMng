using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;

namespace AideaInventoryMng.Tests.Services
{
    public class StockReceiptValidatorTests
    {
        [Theory]
        [InlineData(10, 8, 2, StockReceiptResult.Success)]
        [InlineData(10, 10, 10, StockReceiptResult.Success)]
        [InlineData(10, 11, 11, StockReceiptResult.InvalidState)]
        [InlineData(10, 2, 2147483647, StockReceiptResult.InvalidState)]
        [InlineData(10, 2, 0, StockReceiptResult.InvalidQuantity)]
        [InlineData(2147483646, 0, 1, StockReceiptResult.Success)]
        public void Validate_ReturnsExpectedResult(
            int quantity,
            int reservedQuantity,
            int requestedQuantity,
            StockReceiptResult expected)
        {
            // Arrange
            var stock = new Stock
            {
                Quantity = quantity,
                ReservedQuantity = reservedQuantity,
            };

            var validator = new StockReceiptValidator();

            // Act

            var result = validator.Validate(stock, requestedQuantity);

            //Assert

            Assert.Equal(expected, result);
        }

    }
}
