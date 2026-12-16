using Microsoft.EntityFrameworkCore;
using VaultTech.Business.Factories;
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

builder.Services.AddDbContext<VaultTechDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddScoped<IUserFactory, UserFactory>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IEncryptionStrategy, AesEncryptionStrategy>();
builder.Services.AddSingleton<IKeyProtector>(_ =>
    new MasterKeyProtector(builder.Configuration["Encryption:MasterKey"]));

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


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
