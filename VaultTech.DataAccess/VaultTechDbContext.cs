using Microsoft.EntityFrameworkCore;
using VaultTech.Entities;

namespace VaultTech.DataAccess;

public class VaultTechDbContext : DbContext
{
    public VaultTechDbContext(DbContextOptions<VaultTechDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<VaultFile> VaultFiles => Set<VaultFile>();
    public DbSet<KeyRecord> KeyRecords => Set<KeyRecord>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.UserName).IsUnique();

            e.HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Role>(e =>
        {
            e.HasIndex(r => r.Name).IsUnique();

            e.HasData(
                new Role { Id = 1, Name = "Admin" },
                new Role { Id = 2, Name = "Editor" },
                new Role { Id = 3, Name = "Viewer" });
        });

        modelBuilder.Entity<Folder>(e =>
        {
            e.HasOne(f => f.Parent)
                .WithMany(f => f.Children)
                .HasForeignKey(f => f.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(f => f.Owner)
                .WithMany()
                .HasForeignKey(f => f.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VaultFile>(e =>
        {
            e.HasOne(v => v.Folder)
                .WithMany(f => f.Files)
                .HasForeignKey(v => v.FolderId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(v => v.Owner)
                .WithMany()
                .HasForeignKey(v => v.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(v => v.KeyRecord)
                .WithOne()
                .HasForeignKey<VaultFile>(v => v.KeyRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Permission>(e =>
        {
            e.HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(p => p.VaultFile)
                .WithMany()
                .HasForeignKey(p => p.VaultFileId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(p => p.Folder)
                .WithMany()
                .HasForeignKey(p => p.FolderId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
