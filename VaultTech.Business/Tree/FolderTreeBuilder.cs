using VaultTech.Entities;

namespace VaultTech.Business.Tree;

/// <summary>Veritabanından okunan klasör ve dosya listelerinden ağacı kurar.</summary>
public static class FolderTreeBuilder
{
    public static FolderNode Build(Folder root, IEnumerable<Folder> folders, IEnumerable<VaultFile> files)
    {
        ArgumentNullException.ThrowIfNull(root);

        var subFolders = folders
            .Where(f => f.ParentId is not null && f.Id != root.Id)
            .ToLookup(f => f.ParentId!.Value);
        var filesByFolder = files.ToLookup(f => f.FolderId);
        var visited = new HashSet<int>();

        FolderNode BuildNode(Folder folder)
        {
            var node = new FolderNode(folder);
            if (!visited.Add(folder.Id))
                return node; // Bozuk veride döngü varsa sonsuza kadar inmeyelim.

            foreach (var child in subFolders[folder.Id].OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase))
                node.Add(BuildNode(child));
            foreach (var file in filesByFolder[folder.Id].OrderBy(f => f.FileName, StringComparer.CurrentCultureIgnoreCase))
                node.Add(new FileNode(file));
            return node;
        }

        return BuildNode(root);
    }
}
