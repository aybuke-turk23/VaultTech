# VaultTech kurulum

## Gerekenler

- .NET 9 SDK
- Yeni migration oluşturacaksan: `dotnet tool install -g dotnet-ef --version 9.0.23`

## İlk kurulum

Komutları repo kökünde çalıştır.

### 1. Başlangıç Admin hesabı

Sistemde hiç Admin yoksa uygulama açılırken bir tane oluşturur. Kullanıcı adı ve parola
user-secrets'ta durur; repoya girmez. Parola en az 8 karakter olmalı.

```
dotnet user-secrets set "AdminSeed:UserName" "admin" --project VaultTech.Web
dotnet user-secrets set "AdminSeed:Password" "<en az 8 karakterlik bir parola>" --project VaultTech.Web
```

- Admin zaten varsa bu ayar bir şey yapmaz; parolayı değiştirmek Admin'in parolasını değiştirmez.
- Ayar yoksa uygulama yine açılır, ama günlükte uyarı çıkar ve Admin sayfaları (`/denetim`) açılamaz.
- Bu kullanıcı adıyla Admin olmayan bir hesap zaten varsa, güvenlik için yükseltilmez; başka bir ad seç.

### 2. Şifreleme ana anahtarı

Meral ekleyecek (şifreleme PR'ı ile birlikte).

### 3. Çalıştır

```
dotnet run --project VaultTech.Web --launch-profile https
```

- Veritabanı (`VaultTech.Web/vault.db`) yoksa ilk açılışta oluşturulur; bekleyen migration'lar her açılışta
  kendiliğinden uygulanır. `dotnet ef database update` çalıştırmana gerek yok.
- Kayıt olan herkes Viewer olur ve bir kök klasörü ("Dosyalarım") açılır.

## Testler

```
dotnet test
```

## Notlar

- `vault.db`, `vault.db-wal`, `vault.db-shm` ve `vault-storage/` repoya girmez (`.gitignore`).
- Veritabanını sıfırlamak için uygulamayı kapatıp `VaultTech.Web/vault.db*` dosyalarını sil; sonraki açılışta
  yeniden oluşur ve Admin yeniden oluşturulur.
- Yeni migration:
  `dotnet ef migrations add <Ad> --project VaultTech.DataAccess --startup-project VaultTech.Web`
