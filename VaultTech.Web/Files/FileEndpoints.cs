using System.Security.Claims;
using System.Security.Cryptography;
using VaultTech.Business.Files;

namespace VaultTech.Web.Files;

/// <summary>
/// Dosya indirme adresi: /indir/{id}. Tarayıcı dosyayı doğrudan indirir.
/// İstek, sayfalar gibi IVaultFileService'e (yani Proxy'ye) gider; izin kontrolü ve kayıt orada yapılır.
/// userId her zaman giriş cookie'sinden alınır.
/// </summary>
public static class FileEndpoints
{
    public static void MapFileDownload(this WebApplication app)
    {
        app.MapGet("/indir/{id:int}", async (int id, ClaimsPrincipal user, IVaultFileService files) =>
        {
            if (!int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Results.Unauthorized();

            try
            {
                var file = await files.DownloadAsync(userId, id);
                var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
                return Results.File(file.Content, contentType, file.FileName);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid(); // cookie ayarı gereği /erisim-engellendi sayfasına yönlenir
            }
            catch (InvalidOperationException)
            {
                return Results.NotFound();
            }
            catch (CryptographicException)
            {
                return Results.Problem("Dosya açılamadı: şifreli dosya değiştirilmiş ya da anahtar yanlış.", statusCode: 500);
            }
        }).RequireAuthorization();
    }
}
