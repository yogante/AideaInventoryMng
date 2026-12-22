using System.ComponentModel.DataAnnotations;

namespace AideaInventoryMng.Web.Models.DTO.Users
{
    public class UpdateUserStatusRequest
    {
        public bool IsActive { get; set; }
    }
}
