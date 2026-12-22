namespace AideaInventoryMng.Web.Models.DTO.Users
{
    public class UserResponse
    {
        public string Id { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? FullName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        // 一覧APIにRoleを追加した後に使用
        public string? Role { get; set; }
    }
}
