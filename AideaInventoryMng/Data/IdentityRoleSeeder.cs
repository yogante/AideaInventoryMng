using Microsoft.AspNetCore.Identity;

namespace AideaInventoryMng.Data
{
    public class IdentityRoleSeeder
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public IdentityRoleSeeder(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        public async Task SeedAsync()
        {
            string[] roles = { "Admin", "User" };

            foreach (var roleName in roles)
            {
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    var result = await _roleManager.CreateAsync(
                        new IdentityRole(roleName));

                    if (!result.Succeeded)
                    {
                        var errors = string.Join(
                            ", ",
                            result.Errors.Select(error => error.Description));

                        throw new InvalidOperationException(
                            $"ロール '{roleName}' の作成に失敗しました: {errors}");
                    }
                }

            }

        }

    }
}
