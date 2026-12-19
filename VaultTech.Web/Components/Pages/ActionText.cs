using VaultTech.Business.Permissions;

namespace VaultTech.Web.Components.Pages;

/// <summary>İzinleri sayfalarda Türkçe göstermek için.</summary>
public static class ActionText
{
    public static string Of(FileAction a)
    {
        var parts = new List<string>();
        if (a.HasFlag(FileAction.Read)) parts.Add("Okuma");
        if (a.HasFlag(FileAction.Write)) parts.Add("Yazma");
        if (a.HasFlag(FileAction.Delete)) parts.Add("Silme");
        if (a.HasFlag(FileAction.Share)) parts.Add("Paylaşma");
        return parts.Count == 0 ? "—" : string.Join(", ", parts);
    }
}
