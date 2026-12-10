namespace AideaInventoryMng.Tests
{
    public class UnitTest1
    {
        [Fact]
        public void Add_ReturnsCorrectResult()
        {

            int a = 10;
            int b = 20;

            int result = a + b;

            Assert.Equal(30, result);

        }
    }
}
