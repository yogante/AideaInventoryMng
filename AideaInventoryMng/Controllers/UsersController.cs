using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Users;
using AideaInventoryMng.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AideaInventoryMng.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;


        public UsersController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager
            )
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }


        [HttpGet]
        public async Task<IActionResult> GetUserList()
        {
            var users = await _userManager.Users
                .Select(user => new
                {
                    user.Id,
                    user.UserName,
                    user.Email,
                    user.FullName,
                    user.IsActive,
                    user.CreatedAt
                }).ToListAsync();

            return Ok(users);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(
            [FromBody] CreateUserRequest request)
        {
            if (request.Role != "Admin" &&
                request.Role != "User")
            {
                return BadRequest(new
                {
                    message = "ロールはAdminまたはUserを指定してください。"
                });
            }

            var existingUser = await _userManager.FindByEmailAsync(
                request.Email);

            if (existingUser != null) 
            {
                return Conflict(new
                {
                    message = "このメールアドレスは既に登録されています。"
                });
            }

            // ロール存在のチェック
            if (!await _roleManager.RoleExistsAsync(request.Role))
            {
                return BadRequest(new
                {
                    message = "指定されたロールが存在しません。"
                });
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
                return BadRequest(new
                {
                    errors = createResult.Errors.Select(error =>
                        error.Description)
                });
            }

            // ロール割り当て
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                request.Role);

            if (!roleResult.Succeeded)
            {
                // ロール割り当てに失敗した場合はユーザーを削除
                await _userManager.DeleteAsync(user);

                return BadRequest(new
                {
                    errors = roleResult.Errors.Select(error =>
                        error.Description)
                });
            }

            return StatusCode(201, new
            {
                user.Id,
                user.UserName,
                user.Email,
                user.FullName,
                user.IsActive,
                Role = request.Role,
                user.CreatedAt
            });

        }

        [HttpPut("{id}/role")]
        public async Task<IActionResult> UpdateUserRole(
            string id,
            [FromBody] UpdateUserRoleRequest request)
        {
            // ロールの入力チェック
            if (request.Role != "Admin" &&
                request.Role != "User")
            {
                return BadRequest(new
                {
                    message = "ロールはAdminまたはUserを指定してください。"
                });
            }

            // 対象ユーザーの取得
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "対象ユーザーが見つかりません。"
                });
            }

            // 現在のロールを取得
            var currentRoles = await _userManager.GetRolesAsync(user);

            // 既に指定されたロールの場合
            if (currentRoles.Contains(request.Role))
            {
                return BadRequest(new
                {
                    message = "既に指定されたロールが設定されています。"
                });

            }

            // 最後のAdminをUserに変更することを防止
            if (currentRoles.Contains("Admin") &&
                request.Role == "User")
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin"); ;

                if (admins.Count <= 1)
                {
                    return Conflict(new
                    {
                        message = "最後のAdminユーザーはUserに変更できません。"
                    });
                }
            }

            // 現在のロールを削除
            var removeResult = await _userManager.RemoveFromRolesAsync(
                user, currentRoles);

            if (!removeResult.Succeeded)
            {
                return BadRequest(new
                {
                    errors = removeResult.Errors.Select(error =>
                        error.Description)
                });
            }

            // 新しいロールを割り当て
            var addResult = await _userManager.AddToRoleAsync(
                user, request.Role);

            if (!addResult.Succeeded)
            {
                // 新しいロールの割り当てに失敗した場合は元に戻す
                if (currentRoles.Any())
                {
                    await _userManager.AddToRolesAsync(user, currentRoles);
                }

                return BadRequest(new
                {
                    errors = addResult.Errors.Select(error =>
                        error.Description)
                });
            }

            return Ok(new
            {
                user.Id,
                user.Email,
                user.FullName,
                PreviousRoles = currentRoles,
                NewRole = request.Role
            });

        }

    }
}
