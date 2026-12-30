using TruckTrack.Core.DTOs;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Security;
using TruckTrack.Core.Service;
using FluentValidation;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TruckTrack.Infra.Email;

namespace TruckTrack.Infra.Service
{
    // injecting the three steps, users repo, hasher and the tokens
    public class AuthService(
        IUserRepository users,
        IPasswordHasher hasher,
        ITokenService tokens,
        IValidator<CreateAccountRequestDto> createAccountValidator,
        IValidator<ChangePasswordRequestDto> changePasswordValidator,IValidator<RegisterRequestDto> registerValidator,
         IValidator<ResetPasswordRequestDto> resetValidator,
        IEmailService emailService, IOptions<EmailSettings> emailOptions, ILogger<AuthService> logger) : IAuthService


    {
        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
        {
            var email = dto.Email.Trim();
            var user = await users.GetByEmailAsync(email);

            if (user is null || !user.IsActive || !hasher.Verify(dto.Password, user.PasswordHash))
                throw new UnauthorizedException("Invalid email or password.");

            var (token, expiresAt) = tokens.CreateToken(user);

            return new LoginResponseDto(token, expiresAt, user.Role.Name, user.MustChangePassword);
        }

        public async Task<CreateAccountResponseDto> CreateAccountAsync(CreateAccountRequestDto dto)
        {
            await createAccountValidator.ValidateAndThrowAsync(dto);

            var fullName = dto.FullName.Trim();
            var email = dto.Email.Trim().ToLowerInvariant();
            var phoneNumber = dto.PhoneNumber.Trim();

            if (await users.GetByEmailAsync(email) is not null)
                throw new ConflictException("A user with this email already exists.");

            var roleName = dto.Role.Trim();
            var role = await users.GetRoleByNameAsync(roleName);
            if (role is null)
                throw new BusinessRuleException("Invalid role.");

            var user = new User
            {
                RoleId = role.Id,
                Role = role,
                FullName = fullName,
                Email = email,
                PhoneNumber = phoneNumber,
                PasswordHash = hasher.Hash(dto.TemporaryPassword),
                IsActive = true,
                MustChangePassword = true
            };

            await users.AddAsync(user);
            await users.SaveChangesAsync();

            return new CreateAccountResponseDto(
                user.Id,
                user.FullName,
                user.Email,
                user.PhoneNumber,
                role.Name,
                user.MustChangePassword);
        }

        public async Task ChangePasswordAsync(int userId, ChangePasswordRequestDto dto)
        {
            await changePasswordValidator.ValidateAndThrowAsync(dto);

            var user = await users.GetByIdAsync(userId)
                ?? throw new NotFoundException("User not found.");

            if (!hasher.Verify(dto.CurrentPassword, user.PasswordHash))
                throw new BusinessRuleException("The current password is incorrect.");

            user.PasswordHash = hasher.Hash(dto.NewPassword);
            user.MustChangePassword = false;
            await users.SaveChangesAsync();
        }
        public async Task RegisterAsync(RegisterRequestDto dto)
        {
            await registerValidator.ValidateAndThrowAsync(dto);

            var email = dto.Email.Trim().ToLowerInvariant();
            if (await users.GetByEmailAsync(email) is not null)
                throw new ConflictException("A user with this email already exists.");

            var role = await users.GetRoleByNameAsync(RoleNames.Driver)
                ?? throw new BusinessRuleException("Invalid role.");

            var user = new User
            {
                RoleId = role.Id,
                Role = role,
                FullName = dto.FullName.Trim(),
                Email = email,
                PhoneNumber = dto.PhoneNumber.Trim(),
                PasswordHash = hasher.Hash(dto.Password),
                IsActive = true,
                MustChangePassword = false
            };

            await users.AddAsync(user);
            await users.SaveChangesAsync();
        }
        public async Task ForgotPasswordAsync(ForgotPasswordRequestDto dto)
        {
            var found = await users.GetByEmailAsync(dto.Email);
            if (found is null || !found.IsActive) return;

            var user = (await users.GetByIdAsync(found.Id))!;
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            user.PasswordResetTokenHash = HashToken(token);
            user.PasswordResetExpiresAt = DateTime.UtcNow.AddMinutes(15);
            await users.SaveChangesAsync();

            var link = $"{emailOptions.Value.FrontendBaseUrl.TrimEnd('/')}/reset-password?token={token}";
            try
            {
                await emailService.SendAsync(user.Email, user.FullName, "Reset your TruckTrack password",
                    $"<p><a href=\"{link}\">Reset your password</a></p><p>This link expires in 15 minutes.</p>");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send password reset email.");
            }
        }

        public async Task ResetPasswordAsync(ResetPasswordRequestDto dto)
        {
            await resetValidator.ValidateAndThrowAsync(dto);

            var user = await users.GetByResetTokenHashAsync(HashToken(dto.Token));
            if (user is null || !user.IsActive || user.PasswordResetExpiresAt < DateTime.UtcNow)
                throw new BusinessRuleException("This reset link is invalid or has expired.");

            user.PasswordHash = hasher.Hash(dto.NewPassword);
            user.PasswordResetTokenHash = null;
            user.PasswordResetExpiresAt = null;
            user.MustChangePassword = false;
            await users.SaveChangesAsync();
        }

        private static string HashToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}