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

        [Fact]
        public void Stock_CreatedAt_IsUtc()
        {
            //Arrange
            var before = DateTime.UtcNow;

            //Act
            var stock = new Stock();

            var after = DateTime.UtcNow;

            // Assert
            Assert.Equal(DateTimeKind.Utc, stock.CreatedAt.Kind);
            Assert.InRange(stock.CreatedAt, before, after);
        }

        [Fact]
        public void Stock_Created_VersionIsOne()
        {
            //Arrange
            var stock = new Stock();

            //Assert
            Assert.Equal(1, stock.Version);
        }


        [Fact]
        public void Stock_Created_CanBeUpdated()
        {
            //Arrange
            var stock = new Stock();

            //Act
            stock.Version = 2;

            //Assert
            Assert.Equal(2, stock.Version);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(1, true)]
        [InlineData(100, true)]
        [InlineData(-1, false)]
        [InlineData(int.MaxValue, true)]
        [InlineData(int.MinValue, false)]
        public void Quantity_Validate_ReturnsExpectedResult(
            int quantity,
            bool expectedValid)
        {
            var stock = new Stock
            {
                Quantity = quantity
            };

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
        [InlineData(int.MaxValue, true)]
        [InlineData(int.MinValue, false)]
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
                MemberName = nameof(stock.ReservedQuantity)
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
