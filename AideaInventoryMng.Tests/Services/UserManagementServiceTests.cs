using System;
using System.Collections.Generic;
using System.Text;
using AideaInventoryMng.DTO.Users;
using AideaInventoryMng.Models;
using AideaInventoryMng.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace AideaInventoryMng.Tests.Services
{
    public class UserManagementServiceTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<RoleManager<IdentityRole>> _roleManagerMock;
        private readonly UserManagementService _service;


        public UserManagementServiceTests() 
        {
            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();

            _userManagerMock = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object,
                Options.Create(new IdentityOptions()),
                new PasswordHasher<ApplicationUser>(),
                Array.Empty<IUserValidator<ApplicationUser>>(),
                Array.Empty<IPasswordValidator<ApplicationUser>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                null!,
                Mock.Of<ILogger<UserManager<ApplicationUser>>>());

            var roleStoreMock = new Mock<IRoleStore<IdentityRole>>();

            _roleManagerMock = new Mock<RoleManager<IdentityRole>>(
                roleStoreMock.Object,
                Array.Empty<IRoleValidator<IdentityRole>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                null!);

            _service = new UserManagementService(
                _userManagerMock.Object,
                _roleManagerMock.Object);
        }

        [Fact]
        public async Task CreateUserAsync_ValidRequest_ReturnsSuccess()
        {
            // Arrange：テスト条件の準備
            var request = new CreateUserRequest
            {
                Email = "test@example.com",
                FullName = "テストユーザー",
                Password = "TestPassword123!",
                Role = "User"
            };

            _userManagerMock
                .Setup(x => x.FindByEmailAsync(request.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync(request.Role))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Password))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Role))
                .ReturnsAsync(IdentityResult.Success);

            // Act：Serviceを実行
            var result = await _service.CreateUserAsync(request);

            // Assert：結果を検証
            Assert.True(result.Succeeded);
            Assert.NotNull(result.Value);

            Assert.Equal(request.Email, result.Value.Email);
            Assert.Equal(request.FullName, result.Value.FullName);
            Assert.True(result.Value.IsActive);

            _userManagerMock.Verify(
                x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Password),
                Times.Once);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Role),
                Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_DuplicateEmail_ReturnsFailure()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "existing@example.com",
                FullName = "既存ユーザー",
                Password = "TestPassword123!",
                Role = "User"
            };

            var existingUser = new ApplicationUser
            {
                Email = request.Email,
                UserName = request.Email
            };

            _userManagerMock
                .Setup(x => x.FindByEmailAsync(request.Email))
                .ReturnsAsync(existingUser);

            // Act
            var result = await _service.CreateUserAsync(request);

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("DuplicateEmail", result.ErrorCode);
            Assert.Equal(
                "このメールアドレスは既に登録されています。",
                result.Message);

            // ユーザー作成処理が呼ばれていないことを確認
            _userManagerMock.Verify(
                x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateUserAsync_InvalidRole_ReturnsFailure()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "test@example.com",
                FullName = "テストユーザー",
                Password = "TestPassword123!",
                Role = "SuperAdmin"
            };

            // Act
            var result = await _service.CreateUserAsync(request);

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("InvalidRole", result.ErrorCode);

            // メール検索やユーザー作成が呼ばれていないことを確認
            _userManagerMock.Verify(
                x => x.FindByEmailAsync(It.IsAny<string>()),
                Times.Never);

            _userManagerMock.Verify(
                x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateUserAsync_RoleDoesNotExist_ReturnsFailure()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "test@example.com",
                FullName = "テストユーザー",
                Password = "TestPassword123!",
                Role = "User"
            };

            _userManagerMock
                .Setup(x => x.FindByEmailAsync(request.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync(request.Role))
                .ReturnsAsync(false);

            // Act
            var result = await _service.CreateUserAsync(request);

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("RoleNotFound", result.ErrorCode);

            // ユーザー作成処理に進んでいないことを確認
            _userManagerMock.Verify(
                x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateUserAsync_CreateFails_ReturnsFailure()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "test@example.com",
                FullName = "テストユーザー",
                Password = "weak",
                Role = "User"
            };

            _userManagerMock
                .Setup(x => x.FindByEmailAsync(request.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync(request.Role))
                .ReturnsAsync(true);

            var identityError = new IdentityError
            {
                Code = "PasswordTooShort",
                Description = "パスワードが短すぎます。"
            };

            _userManagerMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Password))
                .ReturnsAsync(IdentityResult.Failed(identityError));

            // Act
            var result = await _service.CreateUserAsync(request);

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("IdentityError", result.ErrorCode);
            Assert.Contains("パスワードが短すぎます。", result.Errors);

            // ロール割り当てには進まないことを確認
            _userManagerMock.Verify(
                x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }


        [Fact]
        public async Task CreateUserAsync_AddToRoleFails_DeletesCreatedUser()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "test@example.com",
                FullName = "テストユーザー",
                Password = "TestPassword123!",
                Role = "User"
            };

            _userManagerMock
                .Setup(x => x.FindByEmailAsync(request.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync(request.Role))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Password))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Role))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "RoleAssignmentFailed",
                        Description = "ロール割り当てに失敗しました。"
                    }));

            _userManagerMock
                .Setup(x => x.DeleteAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.CreateUserAsync(request);

            // Assert
            Assert.False(result.Succeeded);

            _userManagerMock.Verify(
                x => x.DeleteAsync(It.Is<ApplicationUser>(
                    user => user.Email == request.Email)),
                Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_AddToRoleFailsAndDeleteFails_ReturnsBothErrors()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "test@example.com",
                FullName = "テストユーザー",
                Password = "TestPassword123!",
                Role = "User"
            };

            _userManagerMock
                .Setup(x => x.FindByEmailAsync(request.Email))
                .ReturnsAsync((ApplicationUser?)null);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync(request.Role))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Password))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    request.Role))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "RoleAssignmentFailed",
                        Description = "ロール割り当てに失敗しました。"
                    }));

            _userManagerMock
                .Setup(x => x.DeleteAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "DeleteFailed",
                        Description = "ユーザー削除に失敗しました。"
                    }));

            // Act
            var result = await _service.CreateUserAsync(request);

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("RoleAssignmentFailed", result.ErrorCode);

            Assert.Contains(
                "ロール割り当てに失敗しました。",
                result.Errors);

            Assert.Contains(
                "ユーザー削除に失敗しました。",
                result.Errors);

            _userManagerMock.Verify(
                x => x.DeleteAsync(It.IsAny<ApplicationUser>()),
                Times.Once);
        }


        [Fact]
        public async Task UpdateUserRoleAsync_ValidRequest_ReturnsSuccess()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com",
                UserName = "test@example.com",
                IsActive = true
            };

            var currentRoles = new List<string> { "User" };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(user))
                .ReturnsAsync(currentRoles);

            _userManagerMock
                .Setup(x => x.RemoveFromRolesAsync(user, currentRoles))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(user, "Admin"))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateUserRoleAsync(
                user.Id,
                "Admin");

            // Assert
            Assert.True(result.Succeeded);
            Assert.NotNull(result.Value);
            Assert.Equal(user, result.Value.User);
            Assert.Equal("User", Assert.Single(result.Value.PreviousRoles));
            Assert.Equal("Admin", result.Value.NewRole);

            _userManagerMock.Verify(
                x => x.RemoveFromRolesAsync(user, currentRoles),
                Times.Once);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(user, "Admin"),
                Times.Once);
        }


        [Fact]
        public async Task UpdateUserRoleAsync_UserNotFound_ReturnsFailure()
        {
            // Arrange
            var userId = "not-found-user";

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId))
                .ReturnsAsync((ApplicationUser?)null);

            // Act
            var result = await _service.UpdateUserRoleAsync(
                userId,
                "Admin");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("NotFound", result.ErrorCode);

            // ロール取得・変更処理が呼ばれていないことを確認
            _userManagerMock.Verify(
                x => x.GetRolesAsync(It.IsAny<ApplicationUser>()),
                Times.Never);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }


        [Fact]
        public async Task UpdateUserRoleAsync_InvalidRole_ReturnsFailure()
        {
            // Arrange
            var userId = "user-001";

            // Act
            var result = await _service.UpdateUserRoleAsync(
                userId,
                "SuperAdmin");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("InvalidRole", result.ErrorCode);

            // ユーザー検索が呼ばれていないことを確認
            _userManagerMock.Verify(
                x => x.FindByIdAsync(It.IsAny<string>()),
                Times.Never);

            // ロール変更処理が呼ばれていないことを確認
            _userManagerMock.Verify(
                x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateUserRoleAsync_AlreadyAssigned_ReturnsFailure()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com",
                UserName = "test@example.com"
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { "User" });

            // Act
            var result = await _service.UpdateUserRoleAsync(
                user.Id,
                "User");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("AlreadyAssigned", result.ErrorCode);

            // ロール変更処理に進んでいないことを確認
            _userManagerMock.Verify(
                x => x.RemoveFromRolesAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<IEnumerable<string>>()),
                Times.Never);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }


        [Fact]
        public async Task UpdateUserRoleAsync_LastActiveAdmin_ReturnsFailure()
        {
            // Arrange
            var admin = new ApplicationUser
            {
                Id = "admin-001",
                Email = "admin@example.com",
                IsActive = true
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(admin.Id))
                .ReturnsAsync(admin);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(admin))
                .ReturnsAsync(new List<string> { "Admin" });

            _userManagerMock
                .Setup(x => x.GetUsersInRoleAsync("Admin"))
                .ReturnsAsync(new List<ApplicationUser>
                {
            admin
                });

            // Act
            var result = await _service.UpdateUserRoleAsync(
                admin.Id,
                "User");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("LastAdmin", result.ErrorCode);

            // ロール変更処理に進んでいないことを確認
            _userManagerMock.Verify(
                x => x.RemoveFromRolesAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<IEnumerable<string>>()),
                Times.Never);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateUserRoleAsync_MultipleActiveAdmins_AllowsDemotion()
        {
            // Arrange
            var admin = new ApplicationUser
            {
                Id = "admin-001",
                Email = "admin1@example.com",
                IsActive = true
            };

            var anotherAdmin = new ApplicationUser
            {
                Id = "admin-002",
                Email = "admin2@example.com",
                IsActive = true
            };

            var currentRoles = new List<string> { "Admin" };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(admin.Id))
                .ReturnsAsync(admin);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(admin))
                .ReturnsAsync(currentRoles);

            _userManagerMock
                .Setup(x => x.GetUsersInRoleAsync("Admin"))
                .ReturnsAsync(new List<ApplicationUser>
                {
            admin,
            anotherAdmin
                });

            _userManagerMock
                .Setup(x => x.RemoveFromRolesAsync(admin, currentRoles))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(admin, "User"))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateUserRoleAsync(
                admin.Id,
                "User");

            // Assert
            Assert.True(result.Succeeded);
            Assert.NotNull(result.Value);
            Assert.Equal("Admin", Assert.Single(result.Value.PreviousRoles));
            Assert.Equal("User", result.Value.NewRole);

            _userManagerMock.Verify(
                x => x.RemoveFromRolesAsync(admin, currentRoles),
                Times.Once);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(admin, "User"),
                Times.Once);
        }


        [Fact]
        public async Task UpdateUserRoleAsync_RemoveRolesFails_ReturnsFailure()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com"
            };

            var currentRoles = new List<string> { "User" };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(user))
                .ReturnsAsync(currentRoles);

            _userManagerMock
                .Setup(x => x.RemoveFromRolesAsync(user, currentRoles))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "RemoveFailed",
                        Description = "現在のロール削除に失敗しました。"
                    }));

            // Act
            var result = await _service.UpdateUserRoleAsync(
                user.Id,
                "Admin");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("IdentityError", result.ErrorCode);
            Assert.Contains("現在のロール削除に失敗しました。", result.Errors);

            // 新しいロールの割り当てに進まないことを確認
            _userManagerMock.Verify(
                x => x.AddToRoleAsync(user, "Admin"),
                Times.Never);
        }


        [Fact]
        public async Task UpdateUserRoleAsync_AddRoleFails_RollbackSucceeds()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com"
            };

            var currentRoles = new List<string> { "User" };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(user))
                .ReturnsAsync(currentRoles);

            _userManagerMock
                .Setup(x => x.RemoveFromRolesAsync(user, currentRoles))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(user, "Admin"))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "AddFailed",
                        Description = "新しいロールの割り当てに失敗しました。"
                    }));

            _userManagerMock
                .Setup(x => x.AddToRolesAsync(user, currentRoles))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateUserRoleAsync(
                user.Id,
                "Admin");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("RoleAssignmentFailed", result.ErrorCode);
            Assert.Contains("新しいロールの割り当てに失敗しました。", result.Errors);

            // 元のロールへの復旧を確認
            _userManagerMock.Verify(
                x => x.AddToRolesAsync(user, currentRoles),
                Times.Once);
        }


        [Fact]
        public async Task UpdateUserRoleAsync_AddRoleFailsAndRollbackFails_ReturnsBothErrors()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com"
            };

            var currentRoles = new List<string> { "User" };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(user))
                .ReturnsAsync(currentRoles);

            _userManagerMock
                .Setup(x => x.RemoveFromRolesAsync(user, currentRoles))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(user, "Admin"))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "AddFailed",
                        Description = "新しいロールの割り当てに失敗しました。"
                    }));

            _userManagerMock
                .Setup(x => x.AddToRolesAsync(user, currentRoles))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "RollbackFailed",
                        Description = "元のロールへの復旧に失敗しました。"
                    }));

            // Act
            var result = await _service.UpdateUserRoleAsync(
                user.Id,
                "Admin");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("RoleAssignmentFailed", result.ErrorCode);

            Assert.Contains("新しいロールの割り当てに失敗しました。", result.Errors);
            Assert.Contains("元のロールへの復旧に失敗しました。", result.Errors);

            _userManagerMock.Verify(
                x => x.AddToRolesAsync(user, currentRoles),
                Times.Once);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_ValidRequest_ReturnsSuccess()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com",
                IsActive = true
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.UpdateAsync(user))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateUserStatusAsync(
                user.Id,
                false,
                "admin-001");

            // Assert
            Assert.True(result.Succeeded);
            Assert.NotNull(result.Value);
            Assert.False(result.Value.IsActive);

            _userManagerMock.Verify(
                x => x.UpdateAsync(user),
                Times.Once);
        }


        [Fact]
        public async Task UpdateUserStatusAsync_UserNotFound_ReturnsFailure()
        {
            // Arrange
            var userId = "not-found-user";

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId))
                .ReturnsAsync((ApplicationUser?)null);

            // Act
            var result = await _service.UpdateUserStatusAsync(
                userId,
                false,
                "admin-001");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("NotFound", result.ErrorCode);

            _userManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<ApplicationUser>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_AlreadyAssigned_ReturnsFailure()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com",
                IsActive = false
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            // Act
            var result = await _service.UpdateUserStatusAsync(
                user.Id,
                false,
                "admin-001");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("AlreadyAssigned", result.ErrorCode);

            _userManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<ApplicationUser>()),
                Times.Never);
        }


        [Fact]
        public async Task UpdateUserStatusAsync_SelfDeactivation_ReturnsFailure()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "admin-001",
                Email = "admin@example.com",
                IsActive = true
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            // Act
            var result = await _service.UpdateUserStatusAsync(
                user.Id,
                false,
                user.Id);

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("SelfDeactivation", result.ErrorCode);

            _userManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<ApplicationUser>()),
                Times.Never);
        }


        [Fact]
        public async Task UpdateUserStatusAsync_LastActiveAdmin_ReturnsFailure()
        {
            // Arrange
            var admin = new ApplicationUser
            {
                Id = "admin-001",
                Email = "admin@example.com",
                IsActive = true
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(admin.Id))
                .ReturnsAsync(admin);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(admin, "Admin"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.GetUsersInRoleAsync("Admin"))
                .ReturnsAsync(new List<ApplicationUser>
                {
            admin
                });

            // Act
            var result = await _service.UpdateUserStatusAsync(
                admin.Id,
                false,
                "another-user");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("LastAdmin", result.ErrorCode);

            _userManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<ApplicationUser>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_MultipleActiveAdmins_AllowsDeactivation()
        {
            // Arrange
            var admin = new ApplicationUser
            {
                Id = "admin-001",
                Email = "admin1@example.com",
                IsActive = true
            };

            var anotherAdmin = new ApplicationUser
            {
                Id = "admin-002",
                Email = "admin2@example.com",
                IsActive = true
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(admin.Id))
                .ReturnsAsync(admin);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(admin, "Admin"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.GetUsersInRoleAsync("Admin"))
                .ReturnsAsync(new List<ApplicationUser>
                {
            admin,
            anotherAdmin
                });

            _userManagerMock
                .Setup(x => x.UpdateAsync(admin))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateUserStatusAsync(
                admin.Id,
                false,
                "another-user");

            // Assert
            Assert.True(result.Succeeded);
            Assert.False(result.Value!.IsActive);

            _userManagerMock.Verify(
                x => x.UpdateAsync(admin),
                Times.Once);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_UpdateFails_ReturnsFailure()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "test@example.com",
                IsActive = true
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.UpdateAsync(user))
                .ReturnsAsync(IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "UpdateFailed",
                        Description = "ユーザー更新に失敗しました。"
                    }));

            // Act
            var result = await _service.UpdateUserStatusAsync(
                user.Id,
                false,
                "admin-001");

            // Assert
            Assert.False(result.Succeeded);
            Assert.Equal("IdentityError", result.ErrorCode);
            Assert.Contains("ユーザー更新に失敗しました。", result.Errors);

            _userManagerMock.Verify(
                x => x.UpdateAsync(user),
                Times.Once);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_NormalUser_AllowsDeactivation()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "user@example.com",
                IsActive = true
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.UpdateAsync(user))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateUserStatusAsync(
                user.Id,
                false,
                "admin-001");

            // Assert
            Assert.True(result.Succeeded);
            Assert.False(result.Value!.IsActive);

            // 一般UserなのでAdminロール確認は不要
            _userManagerMock.Verify(
                x => x.IsInRoleAsync(user, "Admin"),
                Times.Once);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_ActivateUser_ReturnsSuccess()
        {
            // Arrange
            var user = new ApplicationUser
            {
                Id = "user-001",
                Email = "user@example.com",
                IsActive = false
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.UpdateAsync(user))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateUserStatusAsync(
                user.Id,
                true,
                "admin-001");

            // Assert
            Assert.True(result.Succeeded);
            Assert.True(result.Value!.IsActive);

            _userManagerMock.Verify(
                x => x.UpdateAsync(user),
                Times.Once);
        }


    }
}
