using System.ComponentModel.DataAnnotations;

namespace AideaInventoryMng.DTO.Users
{
    public class UpdateUserRoleRequest
    {
        [Required]
        public string Role { get; set; } = string.Empty;
    }
}
