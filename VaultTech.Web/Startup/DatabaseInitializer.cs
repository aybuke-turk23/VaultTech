using Microsoft.EntityFrameworkCore;
using VaultTech.Business.Services;
using VaultTech.DataAccess;

namespace VaultTech.Web.Startup;

public static class DatabaseInitializer
{
    /// <summary>
    /// Uygulama açılırken veritabanını hazırlar:
    /// 1) Bekleyen migration'ları uygular (yeni klonda vault.db yoksa oluşturur).
    /// 2) Hiç Admin yoksa user-secrets'taki AdminSeed ayarıyla ilk Admin'i oluşturur.
    /// builder.Build()'den sonra çağrılır; dotnet ef komutları bu noktaya gelmediği için etkilenmez.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("VaultTech.Startup");

        await services.GetRequiredService<VaultTechDbContext>().Database.MigrateAsync();

        var seeder = services.GetRequiredService<AdminSeeder>();
        var userName = app.Configuration["AdminSeed:UserName"];
        var result = await seeder.SeedAsync(userName, app.Configuration["AdminSeed:Password"]);

        switch (result)
        {
            case AdminSeedResult.Created:
                logger.LogInformation("Başlangıç Admin hesabı oluşturuldu: {UserName}", userName);
                break;
            case AdminSeedResult.NotConfigured:
                logger.LogWarning(
                    "Sistemde Admin yok ve AdminSeed:UserName / AdminSeed:Password ayarlanmamış. " +
                    "Admin sayfaları açılamaz. Kurulum için KURULUM.md'ye bakın.");
                break;
            case AdminSeedResult.PasswordTooShort:
                logger.LogError(
                    "AdminSeed:Password en az {Min} karakter olmalı; Admin oluşturulmadı.",
                    AdminSeeder.MinPasswordLength);
                break;
            case AdminSeedResult.UserNameTaken:
                logger.LogError(
                    "AdminSeed:UserName ({UserName}) Admin olmayan bir kullanıcıda; güvenlik için yükseltilmedi. " +
                    "Başka bir kullanıcı adı seçin.", userName);
                break;
        }
    }
}
