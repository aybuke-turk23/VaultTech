namespace VaultTech.Business.Tree;

public interface IFolderTreeService
{
    /// <summary>
    /// Kullanıcının kök klasöründen başlayan ağacı döndürür. İzin kontrolü yapmaz; o, Proxy'nin işidir.
    /// Kök klasör yoksa InvalidOperationException fırlatır.
    /// </summary>
    Task<FolderNode> GetTreeAsync(int userId);
}
