using VaultTech.Entities;

namespace VaultTech.Business.Services;

public interface IAuthService
{
    /// <summary>Yeni kullanıcı kaydeder. Kullanıcı adı alınmışsa InvalidOperationException fırlatır.</summary>
    Task<User> RegisterAsync(string userName, string password, string roleName = RoleNames.Viewer);

    /// <summary>Başarılıysa kullanıcıyı, değilse null döndürür. Her deneme AuditLog'a yazılır.</summary>
    Task<User?> LoginAsync(string userName, string password);
}
