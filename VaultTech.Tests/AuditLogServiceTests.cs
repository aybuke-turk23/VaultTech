using VaultTech.Business;
using VaultTech.Business.Events;
using VaultTech.Business.Services;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class AuditLogServiceTests
{
    private const int AdminId = 1, EditorId = 2;

    private readonly FakeUnitOfWork _uow = new();
    private readonly AuditLogService _service;

    public AuditLogServiceTests()
    {
        _uow.RoleRepo.Items.Add(new Role { Id = 1, Name = RoleNames.Admin });
        _uow.RoleRepo.Items.Add(new Role { Id = 2, Name = RoleNames.Editor });
        _uow.UserRepo.Items.Add(new User { Id = AdminId, UserName = "admin", RoleId = 1 });
        _uow.UserRepo.Items.Add(new User { Id = EditorId, UserName = "ayse", RoleId = 2 });

        var t = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
        _uow.AuditRepo.Items.Add(new AuditLog { Id = 1, UserId = EditorId, Action = "Login", TargetType = "User", Success = true, Timestamp = t });
        _uow.AuditRepo.Items.Add(new AuditLog { Id = 2, UserId = null, Action = "Login", TargetType = "User", Success = false, Timestamp = t.AddMinutes(1) });
        _uow.AuditRepo.Items.Add(new AuditLog { Id = 3, UserId = EditorId, Action = VaultEventActions.SecurityAlert, TargetType = "File", Success = false, Timestamp = t.AddMinutes(2) });

        _service = new AuditLogService(_uow);
    }

    [Fact]
    public async Task Admin_KayitlariEnYenisiOnceGorur()
    {
        var list = await _service.GetRecentAsync(AdminId);

        Assert.Equal(new[] { 3, 2, 1 }, list.Select(e => e.Id));
        Assert.Equal("ayse", list[0].UserName);
        Assert.Null(list[1].UserName);
    }

    [Fact]
    public async Task AdminOlmayan_KayitlariGoremez()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.GetRecentAsync(EditorId));
    }

    [Fact]
    public async Task YalnizcaUyarilar_SadeceSecurityAlertDoner()
    {
        var list = await _service.GetRecentAsync(AdminId, alertsOnly: true);

        var only = Assert.Single(list);
        Assert.Equal(VaultEventActions.SecurityAlert, only.Action);
    }

    [Fact]
    public async Task Count_SonucuSinirlar()
    {
        var list = await _service.GetRecentAsync(AdminId, count: 2);

        Assert.Equal(2, list.Count);
    }
}
