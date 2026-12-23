using System.ComponentModel.DataAnnotations;

namespace AideaInventoryMng.Web.Models.DTO.Users
{
    public class CreateUserRequest
    {

        [Required(ErrorMessage = "メールアドレスを入力してください。")]
        [EmailAddress(ErrorMessage = "正しいメールアドレスを入力してください。")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "パスワードを入力してください。")]
        [MinLength(8, ErrorMessage = "パスワードは8文字以上で入力してください。")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "氏名を入力してください。")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "ロールを選択してください。")]
        public string Role { get; set; } = "User";
    }
}
