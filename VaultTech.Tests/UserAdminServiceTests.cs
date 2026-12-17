using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VaultTech.Business;
using VaultTech.Business.Events;
using VaultTech.Business.Factories;
using VaultTech.Business.Security;
using VaultTech.Business.Services;
using VaultTech.DataAccess;
using VaultTech.DataAccess.Repositories;
using VaultTech.Entities;

namespace VaultTech.Tests;

public class UserAdminServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly VaultTechDbContext _context;
    private readonly AuthService _auth;
    private readonly UserAdminService _admin;

    public UserAdminServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _context = new VaultTechDbContext(new DbContextOptionsBuilder<VaultTechDbContext>()
            .UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();

        var unitOfWork = new UnitOfWork(_context);
        var hasher = new Pbkdf2PasswordHasher();
        var events = new EventPublisher(new IVaultEventObserver[] { new AuditLogObserver(unitOfWork) });
        _auth = new AuthService(unitOfWork, new UserFactory(unitOfWork, hasher), hasher, events);
        _admin = new UserAdminService(unitOfWork, events);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private async Task<string> RoleOfAsync(int userId) =>
        (await _context.Users.Include(u => u.Role).SingleAsync(u => u.Id == userId)).Role.Name;

    [Fact]
    public async Task Admin_RolDegistirir_VeOlayYazar()
    {
        var admin = await _auth.RegisterAsync("admin", "Parola-1", RoleNames.Admin);
        var ayse = await _auth.RegisterAsync("ayse", "Parola-1");

        var result = await _admin.ChangeRoleAsync(admin.Id, ayse.Id, RoleNames.Editor);

        Assert.Equal(RoleChangeResult.Changed, result);
        Assert.Equal(RoleNames.Editor, await RoleOfAsync(ayse.Id));

        var log = await _context.AuditLogs.SingleAsync(l => l.Action == VaultEventActions.RoleChange);
        Assert.True(log.Success);
        Assert.Equal(admin.Id, log.UserId);
        Assert.Equal(ayse.Id, log.TargetId);
        Assert.Contains("Viewer -> Editor", log.Details);
    }

    [Fact]
    public async Task AdminOlmayan_RolDegistiremez_VeBasarisizOlayYazar()
    {
        var editor = await _auth.RegisterAsync("editor", "Parola-1", RoleNames.Editor);
        var ayse = await _auth.RegisterAsync("ayse", "Parola-1");

        var result = await _admin.ChangeRoleAsync(editor.Id, ayse.Id, RoleNames.Admin);

        Assert.Equal(RoleChangeResult.NotAuthorized, result);
        Assert.Equal(RoleNames.Viewer, await RoleOfAsync(ayse.Id));
        Assert.False((await _context.AuditLogs.SingleAsync(l => l.Action == VaultEventActions.RoleChange)).Success);
    }

    [Fact]
    public async Task Admin_KendiRolunuDegistiremez()
    {
        var admin = await _auth.RegisterAsync("admin", "Parola-1", RoleNames.Admin);
        await _auth.RegisterAsync("admin2", "Parola-1", RoleNames.Admin);

        var result = await _admin.ChangeRoleAsync(admin.Id, admin.Id, RoleNames.Viewer);

        Assert.Equal(RoleChangeResult.CannotChangeOwnRole, result);
        Assert.Equal(RoleNames.Admin, await RoleOfAsync(admin.Id));
    }

    [Fact]
    public async Task IkiAdmindenBiriDigeriniDusurebilir_HerZamanEnAzBirAdminKalir()
    {
        var admin = await _auth.RegisterAsync("admin", "Parola-1", RoleNames.Admin);
        var admin2 = await _auth.RegisterAsync("admin2", "Parola-1", RoleNames.Admin);

        Assert.Equal(RoleChangeResult.Changed, await _admin.ChangeRoleAsync(admin.Id, admin2.Id, RoleNames.Viewer));

        // Tek Admin kaldı; kendi rolünü düşüremez, Admin olmayan da ona dokunamaz.
        Assert.Equal(RoleChangeResult.CannotChangeOwnRole, await _admin.ChangeRoleAsync(admin.Id, admin.Id, RoleNames.Viewer));
        Assert.Equal(RoleChangeResult.NotAuthorized, await _admin.ChangeRoleAsync(admin2.Id, admin.Id, RoleNames.Viewer));
        Assert.Equal(1, await _context.Users.CountAsync(u => u.Role.Name == RoleNames.Admin));
    }
    [Fact]
    public async Task AyniRol_Unchanged_VeOlmayanRolVeKullanici()
    {
        var admin = await _auth.RegisterAsync("admin", "Parola-1", RoleNames.Admin);
        var ayse = await _auth.RegisterAsync("ayse", "Parola-1");

        Assert.Equal(RoleChangeResult.Unchanged, await _admin.ChangeRoleAsync(admin.Id, ayse.Id, RoleNames.Viewer));
        Assert.Equal(RoleChangeResult.RoleNotFound, await _admin.ChangeRoleAsync(admin.Id, ayse.Id, "Yonetici"));
        Assert.Equal(RoleChangeResult.UserNotFound, await _admin.ChangeRoleAsync(admin.Id, 9999, RoleNames.Editor));
    }

    [Fact]
    public async Task GetUsers_AdminTumKullanicilariGorur_DigerleriGoremez()
    {
        var admin = await _auth.RegisterAsync("admin", "Parola-1", RoleNames.Admin);
        var ayse = await _auth.RegisterAsync("ayse", "Parola-1");

        var users = await _admin.GetUsersAsync(admin.Id);

        Assert.Equal(new[] { "admin", "ayse" }, users.Select(u => u.UserName));
        Assert.Equal(RoleNames.Viewer, users.Single(u => u.UserName == "ayse").RoleName);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _admin.GetUsersAsync(ayse.Id));
    }
}
