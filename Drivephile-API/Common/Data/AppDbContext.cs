using Drivephile_API.Modules.Files;
using Drivephile_API.Modules.Keys;
using Drivephile_API.Modules.Sharing;
using Drivephile_API.Modules.Users;
using Microsoft.EntityFrameworkCore;

namespace Drivephile_API.Common.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}
        
        public DbSet<User> users => Set<User>();
        public DbSet<RefreshToken> refreshTokens => Set<RefreshToken>();
        public DbSet<KeyBundle> keyBundle => Set<KeyBundle>();
        public DbSet<OneTimePreKey> oneTimePreKeys => Set<OneTimePreKey>();
        public DbSet<FileMetadata> fileMetadata => Set<FileMetadata>();
        public DbSet<FileAccessLog> fileAccessLogs => Set<FileAccessLog>();
        public DbSet<FileShareLog> fileShareLogs => Set<FileShareLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(e =>
            {
                e.HasIndex(u => u.Username).IsUnique();
                e.HasIndex(u => u.Email).IsUnique();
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

        }

    }
}
