using AideaInventoryMng.DTO.Users;
using AideaInventoryMng.Models;
using Microsoft.AspNetCore.Identity;

namespace AideaInventoryMng.Services
{
    public class UserManagementService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserManagementService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<UserManagementResult<ApplicationUser>>
            CreateUserAsync(CreateUserRequest request)
        {
            if (request.Role != "Admin" &&
                request.Role != "User")
            {
                return UserManagementResult<ApplicationUser>.Failure(
                    "InvalidRole",
                    "ロールはAdminまたはUserを指定してください。");
            }

            var existingUser = await _userManager.FindByEmailAsync(
                request.Email);

            if (existingUser != null)
            {
                return UserManagementResult<ApplicationUser>.Failure(
                    "DuplicateEmail",
                    "このメールアドレスは既に登録されています。");
            }

            // ロール存在のチェック
            if (!await _roleManager.RoleExistsAsync(request.Role))
            {
                return UserManagementResult<ApplicationUser>.Failure(
                    "RoleNotFound",
                    "指定されたロールが存在しません。");
            }

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FullName = request.FullName,
                IsActive = true,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(
                user,
                request.Password);

            if (!createResult.Succeeded)
            {
                return UserManagementResult<ApplicationUser>.Failure(
                    "IdentityError",
                     "ユーザーの作成に失敗しました。",
                    createResult.Errors.Select(e => e.Description));
            }

            // ロール割り当て
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                request.Role);

            if (!roleResult.Succeeded)
            {

                // ロール割り当てに失敗した場合はユーザーを削除
                var deleteResult = await _userManager.DeleteAsync(user);

                var errors = roleResult.Errors.Select(e =>
                        e.Description).ToList();

                if (!deleteResult.Succeeded)
                {
                    errors.AddRange(deleteResult.Errors
                        .Select(e => e.Description));
                }

                return UserManagementResult<ApplicationUser>.Failure(
                    "RoleAssignmentFailed",
                    "ロールの割り当てに失敗しました。",
                    errors);
            }

            return UserManagementResult<ApplicationUser>.Success(user);

        }


        // ロール変更
        public async Task<UserManagementResult<UserRoleUpdateInfo>>
            UpdateUserRoleAsync(string id, string newRole)
        {
            // ロールの入力チェック
            if (newRole != "Admin" &&
                newRole != "User")
            {
                return UserManagementResult<UserRoleUpdateInfo>.Failure(
                   "InvalidRole",
                   "ロールはAdminまたはUserを指定してください。");
            }

            // 対象ユーザーの取得
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return UserManagementResult<UserRoleUpdateInfo>.Failure(
                   "NotFound",
                   "対象ユーザーが見つかりません。");
            }

            // 現在のロールを取得
            var currentRoles = await _userManager.GetRolesAsync(user);

            // 既に指定されたロールの場合
            if (currentRoles.Contains(newRole))
            {
                return UserManagementResult<UserRoleUpdateInfo>.Failure(
                  "AlreadyAssigned",
                  "既に指定されたロールが設定されています。");
            }

            // 最後のAdminをUserに変更することを防止
            if (currentRoles.Contains("Admin") &&
                newRole == "User")
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                var activeAdmins = admins.Count(admin => admin.IsActive);

                if (activeAdmins <= 1)
                {
                   return UserManagementResult<UserRoleUpdateInfo>.Failure(
                      "LastAdmin",
                      "最後のAdminユーザーはUserに変更できません。");
                }
            }

            // 現在のロールを削除
            var removeResult = await _userManager.RemoveFromRolesAsync(
                user, currentRoles);

            if (!removeResult.Succeeded)
            {
                return UserManagementResult<UserRoleUpdateInfo>.Failure(
                    "IdentityError",
                    "現在のロールの削除に失敗しました。",
                   removeResult.Errors.Select(error => error.Description));
            }

            // 新しいロールを割り当て
            var addResult = await _userManager.AddToRoleAsync(
                user, newRole);

            if (!addResult.Succeeded)
            {
                var rollbackResult = currentRoles.Any()
                    ? await _userManager.AddToRolesAsync(user, currentRoles)
                    : IdentityResult.Success;

                var errors = addResult.Errors
                    .Select(error => error.Description)
                    .ToList();

                // 新しいロールの割り当てに失敗した場合は元に戻す
                if (!rollbackResult.Succeeded)
                {
                    errors.AddRange(rollbackResult.Errors
                        .Select(e => e.Description));
                }

                return UserManagementResult<UserRoleUpdateInfo>.Failure(
                    "RoleAssignmentFailed",
                    "新しいロールの割り当てに失敗しました。",
                   errors);
                
            }

            return UserManagementResult<UserRoleUpdateInfo>.Success(
                new UserRoleUpdateInfo
                {
                    User = user,
                    PreviousRoles = currentRoles,
                    NewRole = newRole
                });
        }




        public async Task<UserManagementResult<ApplicationUser>> 
            UpdateUserStatusAsync(
                string id,
                bool isActive,
                string? currentUserId)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return UserManagementResult<ApplicationUser>.Failure(
                   "NotFound",
                    "対象ユーザーが見つかりません。");
            }

            if (user.IsActive == isActive)
            {
                return UserManagementResult<ApplicationUser>.Failure(
                    "AlreadyAssigned",
                    "既に指定されたステータスが設定されています。");
            }

            if (!isActive && user.Id == currentUserId)
            {
                return UserManagementResult<ApplicationUser>.Failure(
                    "SelfDeactivation",
                    "自分自身を無効化することはできません。");
            }

            if (!isActive &&
               await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");

                var activeAdmins = admins.Count(admin => admin.IsActive);

                if (activeAdmins <= 1)
                {
                    return UserManagementResult<ApplicationUser>.Failure(
                        "LastAdmin",
                        "最後の有効なAdminユーザーは無効化できません。");
                }
            }
            user.IsActive = isActive;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                return UserManagementResult<ApplicationUser>.Failure(
                    "IdentityError",
                    "ユーザーのステータス変更に失敗しました。",
                    result.Errors.Select(e => e.Description));
            }

            return UserManagementResult<ApplicationUser>.Success(user);
 
        }

    }
}
