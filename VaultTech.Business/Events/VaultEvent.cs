namespace VaultTech.Business.Events;

/// <summary>
/// Sistemde olan bir şeyin kaydı (grupça kararlaştırılan ortak olay şekli).
/// Alanlar AuditLog tablosuyla birebir aynıdır; Timestamp her zaman UTC'dir.
/// </summary>
public sealed record VaultEvent
{
    /// <summary>Olmayan bir kullanıcıyla giriş denemesinde boş olabilir.</summary>
    public int? UserId { get; init; }

    /// <summary>Ne olduğu. Değerler için <see cref="VaultEventActions"/>.</summary>
    public required string Action { get; init; }

    /// <summary>Neyin üzerinde olduğu: "User", "File", "Folder".</summary>
    public required string TargetType { get; init; }

    public int? TargetId { get; init; }
    public bool Success { get; init; }
    public string? Details { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>Olay adları. Herkes aynı adı kullansın diye tek yerde tutulur.</summary>
public static class VaultEventActions
{
    public const string Login = "Login";
    public const string Register = "Register";
    public const string RoleChange = "RoleChange";
    public const string FileUpload = "FileUpload";
    public const string FileReplace = "FileReplace";
    public const string FileDownload = "FileDownload";
    public const string FileDelete = "FileDelete";
    public const string FileList = "FileList";
    public const string FolderCreate = "FolderCreate";
    public const string FolderRename = "FolderRename";
    public const string FolderDelete = "FolderDelete";
    public const string PermissionGrant = "PermissionGrant";
    public const string PermissionRevoke = "PermissionRevoke";
    public const string SecurityAlert = "SecurityAlert";
}
