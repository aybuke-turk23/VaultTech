namespace VaultTech.Business.Services;

/// <summary>Giriş yapmış kullanıcının oturumdaki bilgileri.</summary>
public sealed record SessionUser(int Id, string UserName, string RoleName);

/// <summary>
/// Sayfaların giriş yapan kullanıcıyı öğrenmesi için tek yol.
/// userId her zaman buradan alınmalı, sayfadaki bir alandan alınmamalı.
/// </summary>
public interface ISessionService
{
    /// <summary>Giriş yapılmışsa kullanıcıyı, yapılmamışsa null döndürür.</summary>
    Task<SessionUser?> GetCurrentUserAsync();

    /// <summary>Giriş yapılmışsa kullanıcının Id'sini, yapılmamışsa null döndürür.</summary>
    Task<int?> GetCurrentUserIdAsync();
}
