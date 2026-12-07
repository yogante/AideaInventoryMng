namespace AideaInventoryMng.Web.Models.DTO.Stocktakes
{
    public class CreateStocktakeRequest
    {
        public long WarehouseId { get; set; }

        public DateOnly StocktakeDate { get; set; }
    }
}
