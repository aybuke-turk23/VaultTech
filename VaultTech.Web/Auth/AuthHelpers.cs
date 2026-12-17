using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using VaultTech.Entities;

namespace VaultTech.Web.Auth;

public static class AuthHelpers
{
    /// <summary>Oturum cookie'sine yazılacak kimliği oluşturur.</summary>
    public static ClaimsPrincipal CreatePrincipal(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Role, user.Role.Name)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    /// <summary>
    /// Yalnızca uygulama içi adreslere yönlendirir; dışarıya yönlendirme ("//site.com" gibi) "/" olur.
    /// </summary>
    public static string SafeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl) || returnUrl[0] != '/')
            return "/";

        if (returnUrl.Length > 1 && (returnUrl[1] == '/' || returnUrl[1] == '\\'))
            return "/";

        return returnUrl;
    }
}
