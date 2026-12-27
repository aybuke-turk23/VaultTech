namespace VaultTech.Business.Tree;

public interface IFolderTreeService
{
    /// <summary>
    /// Kullanıcının kök klasöründen başlayan ağacı döndürür. İzin kontrolü yapmaz; o, Proxy'nin işidir.
    /// Kök klasör yoksa InvalidOperationException fırlatır.
    /// </summary>
    Task<FolderNode> GetTreeAsync(int userId);

    /// <summary>
    /// Verilen klasörden başlayan alt ağacı döndürür (paylaşılan klasörleri göstermek için).
    /// İzin kontrolü yapmaz; çağıran sayfa önce klasörde okuma izni olduğunu doğrulamalıdır.
    /// Klasör yoksa InvalidOperationException fırlatır.
    /// </summary>
    Task<FolderNode> GetSubtreeAsync(int folderId);
}
