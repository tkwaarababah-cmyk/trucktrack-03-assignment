namespace TruckTrack.Core.DTOs
{
    public record LoginRequestDto(string Email, string Password);

    public record LoginResponseDto(string Token, DateTime ExpiresAt, string Role, bool MustChangePassword);

    public record CreateAccountRequestDto(
        string FullName,
        string Email,
        string PhoneNumber,
        string Role,
        string TemporaryPassword);

    public record CreateAccountResponseDto(
        int Id,
        string FullName,
        string Email,
        string PhoneNumber,
        string Role,
        bool MustChangePassword);

    public record ChangePasswordRequestDto(string CurrentPassword, string NewPassword);
    public record RegisterRequestDto(
     string FullName, string Email, string PhoneNumber, string Password, string ConfirmPassword);

    public record ForgotPasswordRequestDto(string Email);
    public record ResetPasswordRequestDto(string Token, string NewPassword, string ConfirmPassword);
}