using System.ComponentModel.DataAnnotations;

namespace AideaInventoryMng.DTO.Users
{
    public class CreateUserRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]

        public string Password { get; set; } = string.Empty;
        
        [Required]
        public string FullName {  get; set; } = string.Empty;

        [Required]
        public string Role {  get; set; } = "User";

    }
}
