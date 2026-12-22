using System.ComponentModel.DataAnnotations;

namespace AideaInventoryMng.Web.Models.DTO.Users
{
    public class CreateUserRequest
    {
       
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Role { get; set; } = "User";
    }
}
