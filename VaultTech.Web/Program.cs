using Microsoft.EntityFrameworkCore;
using VaultTech.Business.Events;
using VaultTech.Business.Factories;
using VaultTech.Business.Permissions;
using VaultTech.Business.Security;
using VaultTech.Business.Services;
using VaultTech.DataAccess;
using VaultTech.DataAccess.Abstractions;
using VaultTech.DataAccess.Repositories;
using VaultTech.Web.Components;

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

builder.Services.AddDbContext<VaultTechDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddScoped<IUserFactory, UserFactory>();
builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
