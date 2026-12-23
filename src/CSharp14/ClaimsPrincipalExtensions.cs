using System.Security.Claims;

namespace CSharp14;

// Names used in several places live in constants.
public static class AppClaims
{
    public const string Tenant = "tenant";
}

public static class Roles
{
    public const string Admin = "admin";
}

// Extension properties for the current user.
// The tenant comes from the signed JWT, never from a client header.
public static class ClaimsPrincipalExtensions
{
    extension(ClaimsPrincipal user)
    {
        public string? UserId =>
            user.FindFirstValue(ClaimTypes.NameIdentifier);
        public string TenantId => user.FindFirstValue(AppClaims.Tenant)
            ?? throw new InvalidOperationException("No tenant claim");
        public bool IsAdmin => user.IsInRole(Roles.Admin);
    }
}
