# VaultTech

Şifreli dosya kasası. Kullanıcılar dosyalarını klasörlere yükler. Dosyalar diske şifreli olarak yazılır. Kullanıcılar dosya ve klasörleri birbirleriyle paylaşabilir; bir kullanıcıya okuma, yazma, silme ve paylaşma izni ayrı ayrı verilebilir. Yapılan her işlem denetim kaydına düşer.

ASP.NET Core 9 Blazor Web App, EF Core 9 ve SQLite ile yazıldı.

Kurulum ve çalıştırma adımları [KURULUM.md](KURULUM.md) dosyasında.

## Özellikler

- **Kayıt ve giriş:**
  - Parolalar PBKDF2 (SHA-256, 100.000 tur, kullanıcıya özel salt) ile saklanır.
  - Oturum cookie ile tutulur ve her istekte veritabanından yeniden doğrulanır. Rolü değiştirilen kullanıcının yetkisi hemen değişir, yeniden giriş gerekmez.
- **Roller:** Admin, Editor ve Viewer. Kayıt olan herkes Viewer olur. Admin, `/kullanicilar` sayfasından rolleri değiştirir.
  - Admin her dosyaya erişir.
  - Editor, kendisine verilen izinlerin hepsini kullanır.
  - Viewer, başkalarının dosya ve klasörlerinde yalnızca okuyabilir (indirme), kendisine daha fazla izin verilmiş olsa bile. Kullanıcı Editor yapılınca bu izinler hemen geçerli olur.
  - Herkes kendi dosyalarında her şeyi yapabilir.
- **Başlangıç Admin'i:** İlk açılışta, ayarlardaki kullanıcı adı ve parolayla bir Admin hesabı oluşturulur.
- **Dosyalar:**
  - Kullanıcı klasörlerine en fazla 20 MB'lık dosya yükler, indirir ve siler.
  - Dosyalar diskte `vault-storage/` klasöründe rastgele (GUID) adlarla, sıkıştırılmış ve şifreli durur.
- **Klasörler:**
  - Her kullanıcının bir kök klasörü ("Dosyalarım") vardır.
  - Kullanıcı bu klasörün altına klasör oluşturabilir, klasörlerin adını değiştirebilir ve boş klasörleri silebilir.
- **Şifreleme:**
  - Her dosya, kendine ait rastgele bir anahtarla AES-256-GCM kullanılarak şifrelenir.
  - Dosya anahtarı, ana anahtarla şifrelenmiş olarak veritabanında saklanır.
  - Ana anahtar user-secrets'tadır ve repoya girmez.
- **İzinler ve paylaşım:**
  - Bir dosyanın ya da klasörün sahibi, onun üzerinde her şeyi yapabilir.
  - Klasöre verilen izin, klasörün içindeki her şeye geçer.
  - Okuma: indirme. Yazma: klasöre dosya ve alt klasör ekleme, klasörün adını değiştirme, dosyanın yeni sürümünü yükleme. Silme: dosyayı ya da klasörü silme. Paylaşma: başkalarına izin verme ve geri alma.
  - "Benimle paylaşılanlar" sayfası, başkalarının kullanıcıyla paylaştığı dosya ve klasörleri gösterir.
- **Denetim kaydı:**
  - Giriş, kayıt, rol değişikliği, dosya yükleme/indirme/silme, klasör işlemleri ve izin değişiklikleri kaydedilir. Yetkisiz denemeler de dahildir.
  - Admin bu kaydı `/denetim` sayfasında görür.
  - Beş dakika içinde üç başarısız deneme olursa güvenlik uyarısı oluşur.

## Katmanlar

| Proje | Görevi |
|---|---|
| `VaultTech.Entities` | Veritabanı tablolarına karşılık gelen sınıflar: User, Role, Folder, VaultFile, KeyRecord, Permission, AuditLog |
| `VaultTech.DataAccess` | EF Core DbContext, migration'lar, Repository ve Unit of Work |
| `VaultTech.Business` | İş kuralları: giriş, izinler, paylaşım, klasörler, şifreleme, olaylar |
| `VaultTech.Web` | Blazor sayfaları, cookie oturumu, servis kayıtları (`Program.cs`) |
| `VaultTech.Tests` | xUnit testleri. Veritabanı yerine bellekteki sahte bir Unit of Work kullanılır. |

Sayfalar yalnızca Business katmanındaki arayüzleri kullanır. Business katmanı da veritabanına yalnızca Unit of Work üzerinden erişir.

## Kullanılan tasarım desenleri

| Desen | Nerede | Ne işe yarıyor |
|---|---|---|
| Repository | `DataAccess/Abstractions/IRepository.cs`, `DataAccess/Repositories/` | Tablolara erişimi tek bir arayüzün arkasında toplar. |
| Unit of Work | `DataAccess/Abstractions/IUnitOfWork.cs` | Birden fazla tablodaki değişikliği tek `SaveChanges` ile kaydeder. Örneğin kayıt olurken kullanıcı ve kök klasörü birlikte oluşur. |
| Factory | `Business/Factories/UserFactory.cs`, `Business/Processing/FileProcessorFactory.cs` | Yeni kullanıcıyı doğru rol ve parola özetiyle oluşturur. Dosya işleme hattını, hangi adımların gireceğine göre kurar. |
| Strategy | `Business/Security/IEncryptionStrategy.cs`, `AesEncryptionStrategy.cs` | Şifreleme algoritması bir arayüzün arkasında durur, değiştirmek kolaydır. Şu an AES-256-GCM kullanılıyor. |
| Observer | `Business/Events/` (`EventPublisher`, `AuditLogObserver`, `SecurityAlertObserver`) | Servisler yalnızca olay yayınlar. Denetim kaydını yazmak ve güvenlik uyarısı üretmek gözlemcilerin işidir. |
| Composite | `Business/Tree/` (`IVaultItem`, `FolderNode`, `FileNode`) | Klasör ağacında klasör ve dosya aynı arayüzle gezilir. Örneğin bir klasörün toplam boyutu bu yolla hesaplanır. |
| Facade | `Business/Sharing/ISharingService.cs` | Sayfalar paylaşım işlerini tek bir servisten yapar. Kullanıcı arama, izin servisi ve olay yayınlama bu servisin arkasındadır. |
| Decorator | `Business/Processing/` (`CompressionDecorator`, `EncryptionDecorator`, `WatermarkDecorator`) | Dosya yüklenirken önce sıkıştırılır, sonra şifrelenir. İndirilirken ters sırayla açılır; metin dosyalarının sonuna "bu dosyayı X indirdi" satırı eklenir. Her adım ayrı bir sınıftır, istenen adımlar üst üste sarılır. |
| Proxy | `Business/Files/VaultFileServiceProxy.cs` | Dosya servisiyle aynı arayüzü uygular ve her işlemden önce izin servisine sorar. Yetkisi olmayan kullanıcı asıl servise ulaşamaz. Her erişim, reddedilenler de, olay olarak yayınlanır. |

## Sayfalar

| Adres | Kim görür | Ne var |
|---|---|---|
| `/giris`, `/kayit` | Herkes | Giriş ve kayıt formları |
| `/` | Herkes | Ana sayfa. Giriş yapan kullanıcı burada adını ve rolünü görür. |
| `/dosyalar` | Giriş yapanlar | Klasör ağacı; dosya yükleme (en fazla 20 MB), indirme, yeni sürüm yükleme ve silme; klasör oluşturma, yeniden adlandırma ve silme. Paylaşılan klasörlerde düğmeler kullanıcının iznine göre görünür. |
| `/indir/{id}` | İzni olanlar | Dosyayı tarayıcıya indirir (Proxy üzerinden) |
| `/paylasilanlar` | Giriş yapanlar | Benimle paylaşılan dosya ve klasörler. Verilen izne göre indirme, yeni sürüm yükleme, silme ve izinleri yönetme düğmeleri çıkar. |
| `/izinler/dosya/{id}`, `/izinler/klasor/{id}` | Sahip ve paylaşma izni olanlar | Kullanıcı adıyla izin verme ve geri alma |
| `/kullanicilar` | Admin | Kullanıcı listesi ve rol değiştirme |
| `/denetim` | Admin | Denetim kaydı |

## Ekip

- **Aybüke Türk:** varlıklar, veritabanı, Repository ve Unit of Work, giriş ve kayıt, roller ve ilk Admin, klasör yönetimi, arayüz
- **Meral Kölemen:** şifreleme (Strategy), klasör ağacı (Composite), dosya yükleme ve indirme (Decorator)
- **Emine Gülmez:** izinler, olaylar ve denetim kaydı (Observer), paylaşım (Facade), Proxy ve dosya sayfaları
