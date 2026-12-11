using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;

namespace AideaInventoryMng.Tests.Services
{
    public class StockIssueValidatorTests
    {
        [Theory]
        [InlineData(10, 5, 5, StockIssueResult.Success)]
        [InlineData(10, 11, 1, StockIssueResult.InvalidState)]
        [InlineData(10, 8, 9, StockIssueResult.InsufficientStock)]
        [InlineData(10, 0, 0, StockIssueResult.InvalidQuantity)]
        [InlineData(10, 0, -1, StockIssueResult.InvalidQuantity)]
        [InlineData(10, 0, 10, StockIssueResult.Success)]
        public void Validate_ReturnsExpectedResult(
            int quantity,
            int reservedQuantity,
            int requestedQuantity,
            StockIssueResult expected)
        {
            // Arrange
            var stock = new Stock
            {
                Quantity = quantity,
                ReservedQuantity = reservedQuantity,
            };

            // Act

            var validator = new StockIssueValidator();
            var result = validator.Validate(stock, requestedQuantity);

            //Assert

            Assert.Equal(expected, result);

        }
    }
}
