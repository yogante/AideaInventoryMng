using AideaInventoryMng.Models;

namespace AideaInventoryMng.Services
{
    public class UserRoleUpdateInfo
    {
        public ApplicationUser User { get; set; } = null!;

        public IList<string> PreviousRoles { get; set; } = new List<string>();

        public string NewRole { get; set; } = string.Empty;
    }
}
