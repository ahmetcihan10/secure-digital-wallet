using System.Security.Claims;
using DigitalWallet.Application.Common.Interfaces;

namespace DigitalWallet.API.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private const string AdminRole = "Admin";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var value = FindFirst("sub", ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
        }
    }

    public string? Email => FindFirst("email", ClaimTypes.Email);

    public string? Role => FindFirst("role", ClaimTypes.Role);

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public bool IsAdmin => IsAuthenticated && string.Equals(Role, AdminRole, StringComparison.Ordinal);

    private string? FindFirst(params string[] claimTypes)
    {
        var principal = Principal;
        if (principal is null)
        {
            return null;
        }

        foreach (var claimType in claimTypes)
        {
            var value = principal.FindFirst(claimType)?.Value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}
