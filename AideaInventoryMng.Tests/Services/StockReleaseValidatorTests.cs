using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;

namespace AideaInventoryMng.Tests.Services
{


    public class StockReleaseValidatorTests
    {
        [Theory]
        [InlineData(100, 20, 10, StockReleaseResult.Success)]
        [InlineData(100, 20, 20, StockReleaseResult.Success)]

        [InlineData(100, 20, 21, StockReleaseResult.InsufficientReservation)]

        [InlineData(10, 15, 1, StockReleaseResult.InvalidState)]

        [InlineData(100, 20, 0, StockReleaseResult.InvalidQuantity)]
        public void Validate_ReturnsExpectedResult(
            int quantity,
            int reservedQuantity,
            int requestedQuantity,
            StockReleaseResult expected)
        {
            //Arrange
            var stock = new Stock
            {
                Quantity = quantity,
                ReservedQuantity = reservedQuantity
            };

            var validator = new StockReleaseValidator();

            //Act 
            var result = validator.Validate(stock, requestedQuantity);

            //Assert 
            Assert.Equal(expected, result);

        }
    }
}
