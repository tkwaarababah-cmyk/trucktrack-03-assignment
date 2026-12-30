namespace TruckTrack.Core.Entities
{
    public class User
    {
        public int Id { get; set; }
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!; // navigation property to have the Role object
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty; // will be needing this to check the pass later..
        public string? PhotoUrl { get; set; }
        public string? LicenceNumber { get; set; }
        public DateTime? LicenceExpiry { get; set; }
        public bool IsActive { get; set; } = true;
        public bool MustChangePassword { get; set; } = true;
        public string? PasswordResetTokenHash { get; set; }
        public DateTime? PasswordResetExpiresAt { get; set; }
    }
}