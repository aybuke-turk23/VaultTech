namespace VaultTech.Business.Folders;

/// <summary>Bir klasör işleminin sonucu.</summary>
public enum FolderOperationStatus
{
    Success,
    NotAuthorized,
    NotFound,
    InvalidName,
    NameTaken,
    CannotModifyRoot,
    NotEmpty
}

/// <param name="Status">İşlemin sonucu.</param>
/// <param name="FolderId">İşlem yapılan (oluşturmada yeni oluşturulan) klasörün Id'si; başarısızsa null.</param>
public sealed record FolderOperationResult(FolderOperationStatus Status, int? FolderId = null)
{
    public bool Succeeded => Status == FolderOperationStatus.Success;

    public static FolderOperationResult Fail(FolderOperationStatus status) => new(status);
}
