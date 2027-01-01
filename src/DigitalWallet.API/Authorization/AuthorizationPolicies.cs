using Microsoft.AspNetCore.Authorization;

namespace DigitalWallet.API.Authorization;

public static class AuthorizationPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string ActiveUser = "ActiveUser";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(AdminOnly, policy => policy.RequireRole("Admin"));

        options.AddPolicy(ActiveUser, policy => policy
            .RequireAuthenticatedUser()
            .RequireRole("User", "Admin"));
    }
}
