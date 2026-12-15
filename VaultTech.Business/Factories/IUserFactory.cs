using VaultTech.Entities;

namespace VaultTech.Business.Factories;

public interface IUserFactory
{
    /// <summary>
    /// Parolası hash'lenmiş, verilen role bağlı yeni bir User üretir (veritabanına eklemez).
    /// Rol bulunamazsa ArgumentException fırlatır.
    /// </summary>
    Task<User> CreateAsync(string userName, string password, string roleName);
}
