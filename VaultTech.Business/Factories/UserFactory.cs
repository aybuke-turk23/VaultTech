using VaultTech.Business.Security;
using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Factories;

public class UserFactory : IUserFactory
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public UserFactory(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<User> CreateAsync(string userName, string password, string roleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(roleName);

        var role = (await _unitOfWork.Roles.FindAsync(r => r.Name == roleName)).FirstOrDefault()
                   ?? throw new ArgumentException($"Rol bulunamadı: {roleName}", nameof(roleName));

        return new User
        {
            UserName = userName.Trim(),
            PasswordHash = _passwordHasher.Hash(password),
            RoleId = role.Id,
            Role = role,
            CreatedAt = DateTime.UtcNow
        };
    }
}
