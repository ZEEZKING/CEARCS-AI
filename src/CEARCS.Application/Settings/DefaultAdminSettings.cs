using CEARCS.Domain.Enums;

namespace CEARCS.Application.Settings;

public class DefaultAdminSettings
{
    public const string SectionName = "DefaultAdmin";

    public string Username { get; init; } = "admin";
    public string Password { get; init; } = string.Empty;
    public UserRole Role { get; init; } = UserRole.Admin;
}
