namespace VaultTech.Business.Files;

/// <summary>Şifreli dosyaların durduğu yer. Dosya adları GUID'dir; özgün ad yalnızca veritabanında durur.</summary>
public interface IFileStorage
{
    /// <summary>Veriyi yeni bir GUID adıyla kaydeder ve bu adı döndürür (VaultFile.StoredPath).</summary>
    Task<string> SaveAsync(byte[] data);

    /// <summary>Kaydı okur. Yoksa FileNotFoundException fırlatır.</summary>
    Task<byte[]> ReadAsync(string storedName);

    /// <summary>Kaydı siler. Zaten yoksa bir şey yapmaz.</summary>
    Task DeleteAsync(string storedName);
}
