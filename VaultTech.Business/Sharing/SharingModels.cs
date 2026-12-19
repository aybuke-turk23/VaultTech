using VaultTech.Business.Permissions;

namespace VaultTech.Business.Sharing;

public enum ShareTargetType
{
    File,
    Folder
}

/// <summary>Paylaşılan şey: bir dosya ya da bir klasör.</summary>
public sealed record ShareTarget(ShareTargetType Type, int Id);

/// <summary>Bir kullanıcıya doğrudan verilmiş izin satırı.</summary>
public sealed record PermissionEntry(int UserId, string UserName, FileAction Actions, DateTime GrantedAt);

/// <summary>İzin ayarlama sayfasında gösterilen bilgiler.</summary>
public sealed record ShareDetails(string Name, string OwnerName, IReadOnlyList<PermissionEntry> Entries);

/// <summary>"Benimle paylaşılanlar" listesindeki bir satır.</summary>
public sealed record SharedItem(ShareTargetType Type, int Id, string Name, string OwnerName, FileAction Actions);
