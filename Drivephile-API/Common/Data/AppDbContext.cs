using Drivephile_API.Modules.Files;
using Drivephile_API.Modules.Groups;
using Drivephile_API.Modules.Keys;
using Drivephile_API.Modules.Sharing;
using Drivephile_API.Modules.Users;
using Microsoft.EntityFrameworkCore;

namespace Drivephile_API.Common.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> users => Set<User>();
        public DbSet<FailedLoginAttempt> failedLoginAttempts => Set<FailedLoginAttempt>();
        public DbSet<RefreshToken> refreshTokens => Set<RefreshToken>();
        public DbSet<KeyBundle> keyBundle => Set<KeyBundle>();
        public DbSet<OneTimePreKey> oneTimePreKeys => Set<OneTimePreKey>();
        public DbSet<FileMetadata> fileMetadata => Set<FileMetadata>();
        public DbSet<FileAccessLog> fileAccessLogs => Set<FileAccessLog>();
        public DbSet<FileShareLog> fileShareLogs => Set<FileShareLog>();
        public DbSet<Groups> groups => Set<Groups>();
        public DbSet<GroupMember> groupMembers => Set<GroupMember>();
        public DbSet<GroupKey> groupKeys => Set<GroupKey>();
        public DbSet<GroupMessage> groupMessages => Set<GroupMessage>();
        public DbSet<GroupFile> groupFiles => Set<GroupFile>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(e =>
            {
                e.HasIndex(u => u.Username).IsUnique();
                e.HasIndex(u => u.Email).IsUnique();
            });

            modelBuilder.Entity<FailedLoginAttempt>(e =>
            {
                e.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(a => a.AttemptedAt);
            });

            modelBuilder.Entity<RefreshToken>(e =>
            {
                e.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(rt => rt.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(rt => rt.TokenHash).IsUnique();
            });

            modelBuilder.Entity<FileMetadata>(e =>
            {
                e.HasOne<User>()
                 .WithMany()
                 .HasForeignKey(f => f.OwnerId)
                 .OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(f => f.StorageKey).IsUnique();
            });

            modelBuilder.Entity<FileShareLog>(e =>
            {
                e.HasOne<FileMetadata>()
                 .WithMany()
                 .HasForeignKey(fsl => fsl.FileId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<FileAccessLog>(e =>
            {
                e.HasOne<FileMetadata>()
                 .WithMany()
                 .HasForeignKey(fal => fal.FileId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<KeyBundle>(e =>
            {
                e.HasOne<User>()
                 .WithMany()
                 .HasForeignKey(kb => kb.UserId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasIndex(kb => kb.UserId).IsUnique();
            });

            modelBuilder.Entity<OneTimePreKey>(e =>
            {
                e.HasOne<User>()
                 .WithMany()
                 .HasForeignKey(otp => otp.UserId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasIndex(otp => new { otp.UserId, otp.Consumed });
            });

            modelBuilder.Entity<Groups>(e =>
            {
                e.HasOne<User>().WithMany().HasForeignKey(g => g.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<GroupMember>(e =>
            {
                e.HasKey(m => new { m.GroupId, m.UserId });
                e.HasOne<Groups>().WithMany().HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne<User>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(m => m.UserId);
            });

            modelBuilder.Entity<GroupKey>(e =>
            {
                e.HasOne<Groups>().WithMany().HasForeignKey(k => k.GroupId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne<User>().WithMany().HasForeignKey(k => k.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne<User>().WithMany().HasForeignKey(k => k.WrappedBy).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(k => new { k.GroupId, k.UserId, k.Epoch }).IsUnique();
            });

            modelBuilder.Entity<GroupMessage>(e =>
            {
                e.HasOne<Groups>().WithMany().HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne<User>().WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(m => new { m.GroupId, m.SentAt });
            });

            modelBuilder.Entity<GroupFile>(e =>
            {
                e.HasOne<Groups>().WithMany().HasForeignKey(f => f.GroupId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne<FileMetadata>().WithMany().HasForeignKey(f => f.FileId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne<User>().WithMany().HasForeignKey(f => f.AddedBy).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(f => new { f.GroupId, f.FileId }).IsUnique();
            });


        }

    }
}
