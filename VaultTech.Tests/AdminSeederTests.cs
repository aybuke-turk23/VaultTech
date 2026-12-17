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

public class AdminSeederTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly VaultTechDbContext _context;
    private readonly IAuthService _auth;
    private readonly AdminSeeder _seeder;

    public AdminSeederTests()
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
        _seeder = new AdminSeeder(unitOfWork, _auth);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private Task<int> AdminCountAsync() =>
        _context.Users.CountAsync(u => u.Role.Name == RoleNames.Admin);

    [Fact]
    public async Task AdminYoksaVeAyarVarsa_AdminOlusturur()
    {
        var result = await _seeder.SeedAsync("admin", "Admin-Parola-1");

        Assert.Equal(AdminSeedResult.Created, result);
        Assert.Equal(1, await AdminCountAsync());
        Assert.NotNull(await _auth.LoginAsync("admin", "Admin-Parola-1"));
    }

    [Fact]
    public async Task OlusturulanAdmin_KokKlasoruOlur()
    {
        await _seeder.SeedAsync("admin", "Admin-Parola-1");

        var admin = await _context.Users.SingleAsync(u => u.UserName == "admin");
        Assert.Equal(1, await _context.Folders.CountAsync(f => f.OwnerId == admin.Id && f.ParentId == null));
    }

    [Fact]
    public async Task AdminVarsa_HicbirSeyYapmaz()
    {
        await _seeder.SeedAsync("admin", "Admin-Parola-1");

        var result = await _seeder.SeedAsync("admin2", "Admin-Parola-2");

        Assert.Equal(AdminSeedResult.AdminAlreadyExists, result);
        Assert.Equal(1, await AdminCountAsync());
    }

    [Theory]
    [InlineData(null, "Admin-Parola-1")]
    [InlineData("admin", null)]
    [InlineData("  ", "Admin-Parola-1")]
    public async Task AyarEksikse_AdminOlusturmaz(string? userName, string? password)
    {
        var result = await _seeder.SeedAsync(userName, password);

        Assert.Equal(AdminSeedResult.NotConfigured, result);
        Assert.Equal(0, await AdminCountAsync());
    }

    [Fact]
    public async Task KisaParola_AdminOlusturmaz()
    {
        var result = await _seeder.SeedAsync("admin", "kisa");

        Assert.Equal(AdminSeedResult.PasswordTooShort, result);
        Assert.Equal(0, await AdminCountAsync());
    }

    [Fact]
    public async Task KullaniciAdiViewerdaysa_YukseltmezVeAdminOlusturmaz()
    {
        await _auth.RegisterAsync("admin", "Viewer-Parola-1"); // Viewer olarak kayıt

        var result = await _seeder.SeedAsync("admin", "Admin-Parola-1");

        Assert.Equal(AdminSeedResult.UserNameTaken, result);
        Assert.Equal(0, await AdminCountAsync());
        Assert.Equal(RoleNames.Viewer, (await _context.Users.Include(u => u.Role).SingleAsync()).Role.Name);
    }
}
