using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VaultTech.Business;
using VaultTech.Business.Events;
using VaultTech.Business.Factories;
using VaultTech.Business.Security;
using VaultTech.Business.Services;
using VaultTech.DataAccess;
using VaultTech.DataAccess.Repositories;

namespace VaultTech.Tests;

/// <summary>
/// AuthService'i bellekteki gerçek bir SQLite veritabanıyla test eder.
/// xUnit her test için yeni bir örnek oluşturduğundan her test boş bir veritabanıyla başlar.
/// </summary>
public class AuthServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly VaultTechDbContext _context;
    private readonly AuthService _auth;
    private readonly Pbkdf2PasswordHasher _hasher = new();

    public AuthServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<VaultTechDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new VaultTechDbContext(options);
        _context.Database.EnsureCreated(); // Seed'li rolleri de oluşturur.

        var unitOfWork = new UnitOfWork(_context);

        // Uygulamadaki gibi gerçek gözlemciler: kayıt AuditLogObserver'dan, uyarı SecurityAlertObserver'dan gelir.
        var events = new EventPublisher(new IVaultEventObserver[]
        {
            new AuditLogObserver(unitOfWork),
            new SecurityAlertObserver(new FailedAttemptTracker(TimeProvider.System), unitOfWork)
        });

        _auth = new AuthService(unitOfWork, new UserFactory(unitOfWork, _hasher), _hasher, events);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task RegisterAsync_RolVerilmezse_ViewerOlurVeParolaHashlenir()
    {
        var user = await _auth.RegisterAsync("ayse", "Parola-1");

        Assert.True(user.Id > 0);
        Assert.Equal(RoleNames.Viewer, user.Role.Name);
        Assert.NotEqual("Parola-1", user.PasswordHash);
        Assert.True(_hasher.Verify("Parola-1", user.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_KullaniciyaKokKlasorAcar()
    {
        var user = await _auth.RegisterAsync("ayse", "Parola-1");

        var folder = await _context.Folders.SingleAsync();
        Assert.Equal(FolderNames.Root, folder.Name);
        Assert.Null(folder.ParentId);
        Assert.Equal(user.Id, folder.OwnerId);
    }

    [Fact]
    public async Task RegisterAsync_HerKullaniciyaKendiKokKlasorunuAcar()
    {
        var ayse = await _auth.RegisterAsync("ayse", "Parola-1");
        var mehmet = await _auth.RegisterAsync("mehmet", "Parola-2");

        Assert.Equal(1, await _context.Folders.CountAsync(f => f.OwnerId == ayse.Id && f.ParentId == null));
        Assert.Equal(1, await _context.Folders.CountAsync(f => f.OwnerId == mehmet.Id && f.ParentId == null));
    }

    [Fact]
    public async Task RegisterAsync_BasarisizKayit_KlasorAcmaz()
    {
        await _auth.RegisterAsync("ayse", "Parola-1");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.RegisterAsync("ayse", "Baska-Parola"));
        await Assert.ThrowsAsync<ArgumentException>(() => _auth.RegisterAsync("mehmet", "Parola-2", "Yonetici"));

        Assert.Equal(1, await _context.Folders.CountAsync());
    }

    [Fact]
    public async Task RegisterAsync_VerilenRolleKaydeder()
    {
        var user = await _auth.RegisterAsync("editor1", "Parola-1", RoleNames.Editor);

        Assert.Equal(RoleNames.Editor, user.Role.Name);
    }

    [Fact]
    public async Task RegisterAsync_AyniKullaniciAdi_HataVerir()
    {
        await _auth.RegisterAsync("ayse", "Parola-1");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _auth.RegisterAsync("ayse", "Baska-Parola"));
        Assert.Equal(1, await _context.Users.CountAsync());
    }

    [Fact]
    public async Task RegisterAsync_OlmayanRol_HataVerir()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _auth.RegisterAsync("ayse", "Parola-1", "Yonetici"));
        Assert.Equal(0, await _context.Users.CountAsync());
    }

    [Fact]
    public async Task LoginAsync_DogruParola_KullaniciyiDondururVeBasariliLogYazar()
    {
        var registered = await _auth.RegisterAsync("ayse", "Parola-1");

        var user = await _auth.LoginAsync("ayse", "Parola-1");

        Assert.NotNull(user);
        Assert.Equal(registered.Id, user.Id);

        var log = await _context.AuditLogs.SingleAsync(l => l.Action == VaultEventActions.Login);
        Assert.Equal("Login", log.Action);
        Assert.True(log.Success);
        Assert.Equal(registered.Id, log.UserId);
    }

    [Fact]
    public async Task LoginAsync_RolYuklenmemisOlsaBile_RoluDoldurur()
    {
        await _auth.RegisterAsync("editor1", "Parola-1", RoleNames.Editor);
        _context.ChangeTracker.Clear(); // Yeni bir istek gibi: kullanıcı ve rol bellekte değil.

        var user = await _auth.LoginAsync("editor1", "Parola-1");

        Assert.NotNull(user);
        Assert.NotNull(user.Role);
        Assert.Equal(RoleNames.Editor, user.Role.Name);
    }

    [Fact]
    public async Task LoginAsync_YanlisParola_NullDondururVeBasarisizLogYazar()
    {
        var registered = await _auth.RegisterAsync("ayse", "Parola-1");

        var user = await _auth.LoginAsync("ayse", "yanlis");

        Assert.Null(user);

        var log = await _context.AuditLogs.SingleAsync(l => l.Action == VaultEventActions.Login);
        Assert.Equal("Login", log.Action);
        Assert.False(log.Success);
        Assert.Equal(registered.Id, log.UserId);
    }

    [Fact]
    public async Task LoginAsync_OlmayanKullanici_NullDondururVeBasarisizLogYazar()
    {
        var user = await _auth.LoginAsync("yok", "Parola-1");

        Assert.Null(user);

        var log = await _context.AuditLogs.SingleAsync(l => l.Action == VaultEventActions.Login);
        Assert.Equal("Login", log.Action);
        Assert.False(log.Success);
        Assert.Null(log.UserId);
    }

    [Fact]
    public async Task RegisterAsync_BasariliKayit_RegisterOlayiYazar()
    {
        var user = await _auth.RegisterAsync("ayse", "Parola-1");

        var log = await _context.AuditLogs.SingleAsync();
        Assert.Equal(VaultEventActions.Register, log.Action);
        Assert.True(log.Success);
        Assert.Equal(user.Id, log.UserId);
    }

    [Fact]
    public async Task RegisterAsync_BasarisizKayit_OlayYazmaz()
    {
        await _auth.RegisterAsync("ayse", "Parola-1");
        await Assert.ThrowsAsync<InvalidOperationException>(() => _auth.RegisterAsync("ayse", "Baska-Parola"));

        Assert.Equal(1, await _context.AuditLogs.CountAsync());
    }

    [Fact]
    public async Task LoginAsync_UcYanlisParola_GuvenlikUyarisiUretir()
    {
        var user = await _auth.RegisterAsync("ayse", "Parola-1");

        for (var i = 0; i < 3; i++)
            Assert.Null(await _auth.LoginAsync("ayse", "yanlis"));

        var alert = await _context.AuditLogs.SingleAsync(l => l.Action == VaultEventActions.SecurityAlert);
        Assert.Equal(user.Id, alert.UserId);
        Assert.False(alert.Success);
    }

    [Fact]
    public async Task LoginAsync_IkiYanlisParola_UyariUretmez()
    {
        await _auth.RegisterAsync("ayse", "Parola-1");

        await _auth.LoginAsync("ayse", "yanlis");
        await _auth.LoginAsync("ayse", "yanlis");

        Assert.Equal(0, await _context.AuditLogs.CountAsync(l => l.Action == VaultEventActions.SecurityAlert));
    }

    [Fact]
    public async Task LoginAsync_YanlisParolaVeOlmayanKullanici_AyniSonucuVerir()
    {
        await _auth.RegisterAsync("ayse", "Parola-1");

        var wrongPassword = await _auth.LoginAsync("ayse", "yanlis");
        var unknownUser = await _auth.LoginAsync("yok", "yanlis");

        Assert.Null(wrongPassword);
        Assert.Null(unknownUser);
        Assert.Equal(2, await _context.AuditLogs.CountAsync(l => l.Action == VaultEventActions.Login && !l.Success));
    }
}
