using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using VaultTech.DataAccess.Abstractions;

namespace VaultTech.Web.Auth;

/// <summary>
/// Her istekte oturum cookie'sini veritabanıyla karşılaştırır:
/// - Kullanıcı silinmişse oturumu kapatır.
/// - Rolü veya adı değişmişse cookie'yi yeni bilgilerle yeniler (yeniden giriş gerekmez).
/// </summary>
public static class UserPrincipalValidator
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        if (principal is null ||
            !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            await RejectAsync(context);
            return;
        }

        var unitOfWork = context.HttpContext.RequestServices.GetRequiredService<IUnitOfWork>();
        var user = await unitOfWork.Users.GetByIdAsync(userId);
        if (user is null)
        {
            await RejectAsync(context);
            return;
        }

        var role = await unitOfWork.Roles.GetByIdAsync(user.RoleId);
        if (role is null)
        {
            await RejectAsync(context);
            return;
        }

        if (principal.FindFirstValue(ClaimTypes.Role) == role.Name &&
            principal.FindFirstValue(ClaimTypes.Name) == user.UserName)
            return;

        user.Role = role;
        context.ReplacePrincipal(AuthHelpers.CreatePrincipal(user));
        context.ShouldRenew = true;
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
