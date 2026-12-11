using Domain.Entities;
using Domain.Entities.Commons;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Linq.Expressions;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Infrastructure.Context
{
    public class AppDbContext : IdentityDbContext<
        ApplicationUser,
        ApplicationRole,
        string,
        IdentityUserClaim<string>,
        UserRole,
        IdentityUserLogin<string>,
        IdentityRoleClaim<string>,
        IdentityUserToken<string>>
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<TopicsFrames>()
                .HasKey(tf => new { tf.TopicId, tf.FrameId });

            modelBuilder.Entity<TopicsFrames>()
                .HasOne(tf => tf.Topic)
                .WithMany(t => t.TopicsFrames)
                .HasForeignKey(tf => tf.TopicId);

            modelBuilder.Entity<TopicsFrames>()
                .HasOne(tf => tf.Frame)
                .WithMany(f => f.TopicsFrames)
                .HasForeignKey(tf => tf.FrameId);

            // Voucher áp dụng cho nhiều chi nhánh; xoá voucher/chi nhánh thì xoá luôn dòng gán
            modelBuilder.Entity<VoucherBranch>(b =>
            {
                b.HasKey(vb => new { vb.VoucherId, vb.BranchId });
                b.HasOne(vb => vb.Voucher)
                    .WithMany(v => v.VoucherBranches)
                    .HasForeignKey(vb => vb.VoucherId)
                    .OnDelete(DeleteBehavior.Cascade);
                b.HasOne(vb => vb.Branch)
                    .WithMany()
                    .HasForeignKey(vb => vb.BranchId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Photo>(b =>
            {
                // Collation BIN2: so sanh phan biet hoa/thuong. Collation mac dinh cua SQL Server khong phan biet,
                // se lam token base64url mat ~12 bit entropy va de trung index unique.
                b.Property(p => p.AccessToken)
                    .IsUnicode(false)
                    .UseCollation("Latin1_General_BIN2");
                b.HasIndex(p => p.AccessToken).IsUnique();
            });

            modelBuilder.Entity<Photo>()
                .HasIndex(p => p.InvoiceCode);

            modelBuilder.Entity<CaptureSession>(b =>
            {
                b.HasIndex(s => s.InvoiceCode).IsUnique();
                b.Property(s => s.AccessToken)
                    .IsUnicode(false)
                    .UseCollation("Latin1_General_BIN2");
                b.HasIndex(s => s.AccessToken).IsUnique();
                b.HasIndex(s => s.CreatedAt);
                // Booth bi xoa thi giu phien den khi het han (worker xoa), tranh nhieu duong cascade
                b.HasOne(s => s.Booth).WithMany().HasForeignKey(s => s.BoothId).OnDelete(DeleteBehavior.Restrict);
                b.HasMany(s => s.Files).WithOne(f => f.Session!).HasForeignKey(f => f.SessionId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Video>(b =>
            {
                b.HasIndex(v => v.InvoiceCode).IsUnique();
                // Phan biet hoa/thuong, cung ly do voi Photo.AccessToken
                b.Property(v => v.AccessToken)
                    .IsUnicode(false)
                    .UseCollation("Latin1_General_BIN2");
                b.HasIndex(v => v.AccessToken).IsUnique();
            });
                
            // Chan 2 notify EPAY trung ReferenceId chay song song (check-then-insert khong du)
            modelBuilder.Entity<PaymentNotification>()
                .HasIndex(n => n.ReferenceId)
                .IsUnique();

            modelBuilder.Entity<Booths>(b =>
            {
                b.Property(x => x.BoothPaymentId)
                .ValueGeneratedOnAdd()
                .UseIdentityColumn(seed: 1, increment: 1);

                b.HasIndex(x => x.BoothPaymentId).IsUnique();
            });
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (!typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                    continue;

                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var isDeleted = Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
                var deletedAt = Expression.Property(parameter, nameof(BaseEntity.DeletedAt));

                var active = Expression.AndAlso(
                    Expression.Equal(isDeleted, Expression.Constant(false)),
                    Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTime?))));

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(active, parameter));
            }

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
            SeedData.SeedPermission(modelBuilder);
        }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Voucher> Vouchers { get; set; }
        public DbSet<VoucherBranch> VoucherBranches { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<BoothResources> BoothResources { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<Photo> Photos { get; set; }
        public DbSet<CaptureSession> CaptureSessions { get; set; }
        public DbSet<SessionFile> SessionFiles { get; set; }

        public DbSet<Booths> Booths { get; set; }
        public DbSet<BoothHealth> BoothHealth { get; set; }
        public DbSet<BoothError> BoothError { get; set; }
        public DbSet<Frame> Frames { get; set; }
        public DbSet<Topic> Topics { get; set; }
        public DbSet<TopicsFrames> TopicsFrames { get; set; }
        public DbSet<Setting> Settings { get; set; }
        public DbSet<Video> Videos { get; set; }
        public DbSet<BoothHardware> BoothHardwares { get; set; }
        public DbSet<PaymentNotification> PaymentNotifications { get; set; }
        public virtual DbSet<ApplicationRole> ApplicationRole { get; set; }
        public virtual DbSet<RefreshToken> RefreshToken { get; set; }
        public virtual DbSet<RolePermission> RolePermission { get; set; }
        public virtual DbSet<Permission> Permission { get; set; }
        public virtual DbSet<UserRole> UserRole { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }
    }

}