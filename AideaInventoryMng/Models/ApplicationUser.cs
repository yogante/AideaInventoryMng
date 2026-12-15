using Microsoft.AspNetCore.Identity;

namespace AideaInventoryMng.Models
{
    public class ApplicationUser : IdentityUser
    {
        /// <summary>
        /// ユーザーの氏名
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// アカウントの有効・無効
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// アカウント作成日時
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
