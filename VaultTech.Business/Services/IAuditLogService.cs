namespace VaultTech.Business.Services;

/// <summary>Denetim kaydı sayfasında gösterilecek bir satır.</summary>
public sealed record AuditLogEntry(
    int Id,
    DateTime Timestamp,
    string? UserName,
    string Action,
    string TargetType,
    int? TargetId,
    bool Success,
    string? Details);

/// <summary>Denetim kaydını okur. Yalnızca Admin kullanabilir.</summary>
public interface IAuditLogService
{
    /// <summary>
    /// En yeni kayıtları döndürür (en yenisi önce). alertsOnly true ise yalnızca güvenlik uyarıları.
    /// İsteyen kullanıcı Admin değilse UnauthorizedAccessException fırlatır.
    /// </summary>
    Task<IReadOnlyList<AuditLogEntry>> GetRecentAsync(int requesterId, int count = 200, bool alertsOnly = false);
}
