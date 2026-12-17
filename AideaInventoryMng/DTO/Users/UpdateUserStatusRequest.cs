using System.ComponentModel.DataAnnotations;

namespace AideaInventoryMng.DTO.Users
{
    public class UpdateUserStatusRequest
    {
        [Required]
        public bool IsActive { get; set; } 

    }
}
