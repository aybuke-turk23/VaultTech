using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using VaultTech.Business.Services;

namespace VaultTech.Web.Auth;

/// <summary>
/// Oturum bilgisini giriş cookie'sinden okur. Sayfa yenilense de oturum düşmez.
/// Razor bileşenlerinde (sayfalarda) kullanılmak içindir.
/// </summary>
public sealed class CookieSessionService : ISessionService
{
    private readonly AuthenticationStateProvider _authStateProvider;

    public CookieSessionService(AuthenticationStateProvider authStateProvider)
    {
        _authStateProvider = authStateProvider;
    }

    public async Task<SessionUser?> GetCurrentUserAsync()
    {
        var state = await _authStateProvider.GetAuthenticationStateAsync();
        var principal = state.User;

        if (principal.Identity?.IsAuthenticated != true)
            return null;

        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return null;

        return new SessionUser(
            id,
            principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty);
    }

    public async Task<int?> GetCurrentUserIdAsync() => (await GetCurrentUserAsync())?.Id;
}
