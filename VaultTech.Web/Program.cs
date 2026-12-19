using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaultTech.Business.Events;
using VaultTech.Business.Files;
using VaultTech.Business.Factories;
using VaultTech.Business.Folders;
using VaultTech.Business.Permissions;
using VaultTech.Business.Processing;
using VaultTech.Business.Security;
using VaultTech.Business.Services;
using VaultTech.Business.Sharing;
using VaultTech.Business.Tree;
using VaultTech.DataAccess;
using VaultTech.DataAccess.Abstractions;
using VaultTech.DataAccess.Repositories;
using VaultTech.Web.Auth;
using VaultTech.Web.Components;
using VaultTech.Web.Files;
using VaultTech.Web.Startup;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// İzinler ve denetim kaydı (Emine)
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddSingleton(_ => new FailedAttemptTracker(TimeProvider.System));
builder.Services.AddScoped<IVaultEventObserver, AuditLogObserver>();
builder.Services.AddScoped<IVaultEventObserver, SecurityAlertObserver>();
builder.Services.AddScoped<IEventPublisher, EventPublisher>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<ISharingService, SharingService>();

builder.Services.AddDbContext<VaultTechDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddScoped<IUserFactory, UserFactory>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IEncryptionStrategy, AesEncryptionStrategy>();
builder.Services.AddSingleton<IKeyProtector>(_ =>
    new MasterKeyProtector(builder.Configuration["Encryption:MasterKey"]));
builder.Services.AddScoped<IFolderTreeService, FolderTreeService>();
builder.Services.AddSingleton<IFileStorage>(_ =>
    new DiskFileStorage(Path.Combine(builder.Environment.ContentRootPath, "vault-storage")));
builder.Services.AddSingleton<IFileProcessorFactory, FileProcessorFactory>();
builder.Services.AddScoped<VaultFileService>();
// Proxy deseni: sayfalar IVaultFileService istediğinde gerçek servisi değil, onu saran Proxy'yi alır.
// Proxy önce izni kontrol eder, olayı yayınlar; izin varsa isteği gerçek servise iletir.
builder.Services.AddScoped<IVaultFileService>(sp => new VaultFileServiceProxy(
    sp.GetRequiredService<VaultFileService>(),
    sp.GetRequiredService<IPermissionService>(),
    sp.GetRequiredService<IEventPublisher>()));
builder.Services.AddScoped<IFolderService, FolderService>();
builder.Services.AddScoped<AdminSeeder>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();

// Oturum: giriş cookie'si. Sayfa yenilense de oturum düşmez.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/giris";
        o.LogoutPath = "/cikis";
        o.AccessDeniedPath = "/erisim-engellendi";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.Name = "VaultTech.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        // Geliştirmede "http" profiliyle de giriş yapılabilsin; diğer ortamlarda cookie yalnızca HTTPS ile gider.
        o.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        // Her istekte: silinen kullanıcının oturumunu kapat, değişen rolü cookie'ye yansıt.
        o.Events.OnValidatePrincipal = UserPrincipalValidator.ValidateAsync;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<ISessionService, CookieSessionService>();

var app = builder.Build();

// Ana anahtar yoksa ya da geçersizse uygulama ilk dosya işleminde değil, açılışta dursun.
app.Services.GetRequiredService<IKeyProtector>();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Çıkış: yalnızca POST ve antiforgery token ile (form alanı olduğu için token otomatik doğrulanır).
app.MapPost("/cikis", async (HttpContext context, [FromForm] string? returnUrl) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.LocalRedirect(AuthHelpers.SafeReturnUrl(returnUrl));
});

// Dosya indirme: /indir/{id} (Proxy üzerinden).
app.MapFileDownload();

// Migration'ları uygula ve gerekirse ilk Admin'i oluştur (bkz. KURULUM.md).
await app.InitializeDatabaseAsync();

app.Run();
