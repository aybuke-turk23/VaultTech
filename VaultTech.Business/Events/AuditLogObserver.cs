using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Events;

/// <summary>Her olayı AuditLog tablosuna yazar.</summary>
public class AuditLogObserver : IVaultEventObserver
{
    private readonly IUnitOfWork _unitOfWork;

    public AuditLogObserver(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task OnEventAsync(VaultEvent e)
    {
        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            UserId = e.UserId,
            Action = e.Action,
            TargetType = e.TargetType,
            TargetId = e.TargetId,
            Success = e.Success,
            Details = e.Details,
            Timestamp = e.Timestamp
        });
        await _unitOfWork.SaveChangesAsync();
    }
}
