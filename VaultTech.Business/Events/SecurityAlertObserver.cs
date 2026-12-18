using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Events;

/// <summary>
/// Kısa sürede art arda başarısız denemeler olursa (varsayılan: 5 dakikada 3) bir güvenlik uyarısı
/// üretir. Uyarı AuditLog'a "SecurityAlert" olarak yazılır; Admin denetim sayfasında görür.
/// </summary>
public class SecurityAlertObserver : IVaultEventObserver
{
    private readonly FailedAttemptTracker _tracker;
    private readonly IUnitOfWork _unitOfWork;

    public SecurityAlertObserver(FailedAttemptTracker tracker, IUnitOfWork unitOfWork)
    {
        _tracker = tracker;
        _unitOfWork = unitOfWork;
    }

    public async Task OnEventAsync(VaultEvent e)
    {
        if (e.Success || e.Action == VaultEventActions.SecurityAlert)
            return;

        // Kullanıcı biliniyorsa ona göre, bilinmiyorsa (olmayan kullanıcıyla giriş) Details'e göre say.
        var key = e.UserId is int id ? $"user:{id}" : $"details:{e.Details}";
        if (!_tracker.RecordFailure(key))
            return;

        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = e.UserId,
            Action = VaultEventActions.SecurityAlert,
            TargetType = e.TargetType,
            TargetId = e.TargetId,
            Success = false,
            Details = $"{_tracker.Window.TotalMinutes:0} dakikada {_tracker.Threshold} başarısız deneme. Son işlem: {e.Action}. {e.Details}".Trim(),
            Timestamp = DateTime.UtcNow
        });
        await _unitOfWork.SaveChangesAsync();
    }
}
