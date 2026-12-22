using System.ComponentModel.DataAnnotations;

namespace AideaInventoryMng.Web.Models.DTO.Users
{
    public class UpdateUserRoleRequest
    {
        public string Role { get; set; } = string.Empty;
    }
}
