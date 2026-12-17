namespace VaultTech.Business.Permissions;

/// <summary>
/// Bir dosya üzerinde yapılabilecek işlemler. [Flags] sayesinde birden fazlası birlikte verilebilir:
/// FileAction.Read | FileAction.Write
/// </summary>
[Flags]
public enum FileAction
{
    None = 0,
    Read = 1,
    Write = 2,
    Delete = 4,
    Share = 8,
    All = Read | Write | Delete | Share
}
