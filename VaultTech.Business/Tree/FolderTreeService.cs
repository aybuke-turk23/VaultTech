using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Tree;

public class FolderTreeService : IFolderTreeService
{
    private readonly IUnitOfWork _unitOfWork;

    public FolderTreeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<FolderNode> GetTreeAsync(int userId)
    {
        var root = (await _unitOfWork.Folders.FindAsync(f => f.OwnerId == userId && f.ParentId == null))
                   .OrderBy(f => f.Id)
                   .FirstOrDefault()
                   ?? throw new InvalidOperationException("Kullanıcının kök klasörü bulunamadı.");

        return await BuildFromAsync(root);
    }

    public async Task<FolderNode> GetSubtreeAsync(int folderId)
    {
        var start = await _unitOfWork.Folders.GetByIdAsync(folderId)
                    ?? throw new InvalidOperationException("Klasör bulunamadı.");

        return await BuildFromAsync(start);
    }

    private async Task<FolderNode> BuildFromAsync(Folder root)
    {
        // Alt klasörleri kat kat oku: kökün çocukları, onların çocukları...
        var folders = new List<Folder> { root };
        var seen = new HashSet<int> { root.Id };
        var level = new List<int> { root.Id };
        while (level.Count > 0)
        {
            var ids = level;
            var children = await _unitOfWork.Folders.FindAsync(f => f.ParentId != null && ids.Contains(f.ParentId.Value));
            level = new List<int>();
            foreach (var child in children)
            {
                if (seen.Add(child.Id))
                {
                    folders.Add(child);
                    level.Add(child.Id);
                }
            }
        }

        var folderIds = folders.Select(f => f.Id).ToList();
        var files = await _unitOfWork.VaultFiles.FindAsync(f => folderIds.Contains(f.FolderId));

        return FolderTreeBuilder.Build(root, folders, files);
    }
}
