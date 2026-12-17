using VaultTech.DataAccess.Abstractions;

namespace VaultTech.Business.Services;

public enum AdminSeedResult
{
    /// <summary>Sistemde zaten bir Admin var; hiçbir şey yapılmadı.</summary>
    AdminAlreadyExists,

    /// <summary>Admin yok ama kullanıcı adı veya parola ayarlanmamış.</summary>
    NotConfigured,

    /// <summary>Ayarlanan parola en az <see cref="AdminSeeder.MinPasswordLength"/> karakter değil.</summary>
    PasswordTooShort,

    /// <summary>Bu kullanıcı adı Admin olmayan bir kullanıcıda; sessizce yükseltilmez.</summary>
    UserNameTaken,

    /// <summary>Başlangıç Admin hesabı oluşturuldu.</summary>
    Created
}

/// <summary>
/// Sistemde hiç Admin yoksa, ayarlardan (user-secrets) okunan kullanıcı adı ve parolayla
/// bir Admin hesabı oluşturur. Uygulama her açıldığında çalışır; Admin varsa bir şey yapmaz.
/// </summary>
public class AdminSeeder
{
    public const int MinPasswordLength = 8;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuthService _authService;

    public AdminSeeder(IUnitOfWork unitOfWork, IAuthService authService)
    {
        _unitOfWork = unitOfWork;
        _authService = authService;
    }

    public async Task<AdminSeedResult> SeedAsync(string? userName, string? password)
    {
        var adminRole = (await _unitOfWork.Roles.FindAsync(r => r.Name == RoleNames.Admin)).Single();
        var admins = await _unitOfWork.Users.FindAsync(u => u.RoleId == adminRole.Id);
        if (admins.Count > 0)
            return AdminSeedResult.AdminAlreadyExists;

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password))
            return AdminSeedResult.NotConfigured;

        if (password.Length < MinPasswordLength)
            return AdminSeedResult.PasswordTooShort;

        var name = userName.Trim();
        var existing = await _unitOfWork.Users.FindAsync(u => u.UserName == name);
        if (existing.Count > 0)
            return AdminSeedResult.UserNameTaken;

        await _authService.RegisterAsync(name, password, RoleNames.Admin);
        return AdminSeedResult.Created;
    }
}
