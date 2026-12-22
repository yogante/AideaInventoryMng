using System.Runtime.ConstrainedExecution;
using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Users;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace AideaInventoryMng.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        
        private readonly UserManagementService _userManagementService;

        public UsersController(
            UserManager<ApplicationUser> userManager,
            UserManagementService userManagementService
            )
        {
            _userManager = userManager;
            _userManagementService = userManagementService;
        }


        [HttpGet]
        public async Task<IActionResult> GetUserList()
        {
            var users = await _userManager.Users
                .OrderBy(user => user.CreatedAt)
                .ToListAsync();

            var userList = new List<object>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userList.Add(new
                {
                    user.Id,
                    user.UserName,
                    user.Email,
                    user.FullName,
                    user.IsActive,
                    user.CreatedAt,
                    Role = roles.FirstOrDefault() ?? string.Empty
                });
            }

            return Ok(userList);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(
            [FromBody] CreateUserRequest request)
        {
            var result = await _userManagementService.CreateUserAsync(request);

            if (!result.Succeeded)
            {
                return result.ErrorCode switch
                {
                    "DuplicateEmail" =>
                        Conflict(new { message = result.Message }),

                    "InvalidRole" or "RoleNotFound" =>
                        BadRequest(new { message = result.Message }),

                    _ => BadRequest(new
                    {
                        message = result.Message,
                        errors = result.Errors
                    })
                };
            }

            var user = result.Value!;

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
            var result = await _userManagementService.UpdateUserRoleAsync(
                id,
                request.Role);

            if (!result.Succeeded)
            {
                return result.ErrorCode switch
                {
                    "NotFound" =>
                        NotFound(new { message = result.Message }),

                    "LastAdmin" =>
                        Conflict(new { message = result.Message }),

                    "InvalidRole" or "AlreadyAssigned" =>
                        BadRequest(new { message = result.Message }),

                    _ => BadRequest(new
                    {
                        message = result.Message,
                        errors = result.Errors
                    })
                };

            }

            var updateInfo = result.Value!;
            var user = updateInfo.User;
            
            return Ok(new
            {
                user.Id,
                user.Email,
                user.FullName,
                PreviousRoles = updateInfo.PreviousRoles,
                NewRole = updateInfo.NewRole
            });

        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateUserStatus(
            string id,
            [FromBody] UpdateUserStatusRequest request)
        {

            var currentUserId = _userManager.GetUserId(User);

            var result = await _userManagementService.UpdateUserStatusAsync(
                id, 
                request.IsActive,
                currentUserId);

            if (!result.Succeeded)
            {
                return result.ErrorCode switch
                {
                    "NotFound" =>
                        NotFound(new { message = result.Message }),

                    "LastAdmin" =>
                        Conflict(new { message = result.Message }),

                    "AlreadyAssigned" or "SelfDeactivation" =>
                        BadRequest(new { message = result.Message }),

                    _ => BadRequest(new
                    {
                        message = result.Message,
                        errors = result.Errors
                    })
                };
            }
            
            // ステータス変更後のユーザー情報
            var user = result.Value!;

            return Ok(new
            {
                user.Id,
                user.Email,
                user.FullName,
                user.IsActive
            });
        }

    }
}
