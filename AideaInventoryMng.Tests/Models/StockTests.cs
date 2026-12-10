using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using AideaInventoryMng.Models;
using Xunit;

namespace AideaInventoryMng.Tests.Models
{
    public class StockTests
    {
        [Fact]
        public void Stock_Created_HasDefaultValues()
        {
            // Arrange（準備）
            var stock = new Stock();

            // Assert（検証）
            Assert.Equal(0, stock.Id);
            Assert.Equal(0, stock.ProductId);
            Assert.Equal(0, stock.LocationId);
            Assert.Equal(0, stock.Quantity);
            Assert.Equal(0, stock.ReservedQuantity);
            Assert.Equal(1, stock.Version);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(1, true)]
        [InlineData(100, true)]
        [InlineData(-1, false)]
        public void Quantity_Validate_ReturnsExpectedResult(
            int quantity,
            bool expectedValid)
        {
            var stock = new Stock
            {
                Quantity = quantity
            };

            var context = new ValidationContext(stock);

            var results = new List<ValidationResult>();

            bool isValid = Validator.TryValidateProperty(
                stock.Quantity,
                new ValidationContext(stock) {
                MemberName = nameof(stock.Quantity)
                }, 
                results);

            // Assert（検証）
            Assert.Equal(expectedValid, isValid);
        }

        [Theory]
        [InlineData(0,true)]
        [InlineData(1, true)]
        [InlineData(50, true)]
        [InlineData(-1, false)]
        public void ReservedQuantity_Validate_ReturnsExpectedResult(
            int reservedQuantity,
            bool expectedValid)
        { 
            // Arrange（準備）
            var stock = new Stock
            {
                ReservedQuantity = reservedQuantity
            };

            var context = new ValidationContext(stock)
            {
                MemberName = nameof(stock.Quantity)
            };

            var results = new List<ValidationResult>();

            //Act（実行）

            bool isValid = Validator.TryValidateProperty(
                stock.ReservedQuantity,
                context,
                results
                );

            //Assert(検証)
            Assert.Equal(expectedValid, isValid);


        }


        [Theory]
        [InlineData(100, 20, 80)]
        [InlineData(50, 50, 0)]
        [InlineData(10, 0, 10)]
        [InlineData(10, 15, -5)]
        public void AvailableQuantity_ReturnsCorrectValue(
            int quantity,
            int reservedQuantity,
            int expectedAvailable)
        {
            // Arrange
            var stock = new Stock
            {
                Quantity = quantity,
                ReservedQuantity = reservedQuantity
            };

            //Act 
            var actualAvailable = stock.AvailableQuantity;

            //Assert
            Assert.Equal(expectedAvailable, actualAvailable);


        }
    }
}
