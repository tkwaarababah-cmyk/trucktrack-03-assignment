using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckTrack.Core.DTOs;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Service;
using TruckTrack.Core.Entities;

namespace TruckTrack.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto dto)
        {
            return Ok(await authService.LoginAsync(dto));
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost("accounts")]
        public async Task<ActionResult<CreateAccountResponseDto>> CreateAccount(CreateAccountRequestDto dto)
        {
            var account = await authService.CreateAccountAsync(dto);
            return StatusCode(StatusCodes.Status201Created, account);
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult> ChangePassword(ChangePasswordRequestDto dto)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedException("Invalid authenticated user.");

            await authService.ChangePasswordAsync(userId, dto);
            return NoContent();
        }
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<ActionResult> Register(RegisterRequestDto dto)
        {
            await authService.RegisterAsync(dto);
            return StatusCode(StatusCodes.Status201Created);
        }
        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<ActionResult> ForgotPassword(ForgotPasswordRequestDto dto)
        {
            await authService.ForgotPasswordAsync(dto);
            return NoContent();
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<ActionResult> ResetPassword(ResetPasswordRequestDto dto)
        {
            await authService.ResetPasswordAsync(dto);
            return NoContent();
        }
    }
}