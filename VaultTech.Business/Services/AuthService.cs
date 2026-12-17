using VaultTech.Business.Events;
using VaultTech.Business.Factories;
using VaultTech.Business.Security;
using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserFactory _userFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEventPublisher _events;

    // Kullanıcı bulunamadığında da aynı maliyette doğrulama yapılsın diye kullanılan sahte hash.
    private readonly Lazy<string> _dummyHash;

    public AuthService(
        IUnitOfWork unitOfWork,
        IUserFactory userFactory,
        IPasswordHasher passwordHasher,
        IEventPublisher events)
    {
        _unitOfWork = unitOfWork;
        _userFactory = userFactory;
        _passwordHasher = passwordHasher;
        _events = events;
        _dummyHash = new Lazy<string>(() => _passwordHasher.Hash(Guid.NewGuid().ToString()));
    }

    public async Task<User> RegisterAsync(string userName, string password, string roleName = RoleNames.Viewer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        var name = userName.Trim();

        var existing = await _unitOfWork.Users.FindAsync(u => u.UserName == name);
        if (existing.Count > 0)
            throw new InvalidOperationException($"'{name}' kullanıcı adı zaten kullanılıyor.");

        var user = await _userFactory.CreateAsync(name, password, roleName);
        await _unitOfWork.Users.AddAsync(user);

        // Her kullanıcının bir kök klasörü olur; yoksa ilk dosya yüklenemez.
        // Kullanıcıyla aynı SaveChanges içinde eklenir: ya ikisi birden kaydedilir ya hiçbiri.
        await _unitOfWork.Folders.AddAsync(new Folder
        {
            Name = FolderNames.Root,
            ParentId = null,
            Owner = user,
            CreatedAt = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();

        // Yalnızca başarılı kayıt yayınlanır. Başarısız kayıt (alınmış ad) güvenlik açısından
        // anlamlı değil ve SecurityAlertObserver'da yanlış uyarı üretirdi.
        await _events.PublishAsync(new VaultEvent
        {
            UserId = user.Id,
            Action = VaultEventActions.Register,
            TargetType = "User",
            TargetId = user.Id,
            Success = true,
            Details = $"UserName: {name}"
        });

        return user;
    }

    public async Task<User?> LoginAsync(string userName, string password)
    {
        var name = (userName ?? string.Empty).Trim();

        var user = name.Length == 0
            ? null
            : (await _unitOfWork.Users.FindAsync(u => u.UserName == name)).FirstOrDefault();

        // Kullanıcı yoksa da hash doğrulaması yapılır; böylece iki durum aynı sonucu ve benzer süreyi verir.
        bool success;
        if (user is not null)
        {
            success = _passwordHasher.Verify(password, user.PasswordHash);
        }
        else
        {
            _passwordHasher.Verify(password, _dummyHash.Value);
            success = false;
        }

        // Kaydı AuditLogObserver yazar; art arda başarısız denemelerde SecurityAlertObserver uyarı üretir.
        await _events.PublishAsync(new VaultEvent
        {
            UserId = user?.Id,
            Action = VaultEventActions.Login,
            TargetType = "User",
            TargetId = user?.Id,
            Success = success,
            Details = $"UserName: {name}"
        });

        if (!success)
            return null;

        // FindAsync rolü yüklemez; oturum için rol adı gerekiyor.
        // Rol zaten izleniyorsa EF onu kullanıcıya bağlamıştır, yoksa burada yüklenir.
        if (user!.Role is null)
        {
            user.Role = await _unitOfWork.Roles.GetByIdAsync(user.RoleId)
                        ?? throw new InvalidOperationException($"Kullanıcının rolü bulunamadı: {user.RoleId}");
        }

        return user;
    }
}
