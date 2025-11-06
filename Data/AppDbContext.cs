using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Models;

namespace DontKnowProjectAPI.Data
{
    public class AppDBContext : DbContext
    {
        public AppDBContext(DbContextOptions<AppDBContext> options) : base(options) { }

        public DbSet<Users> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItems> OrderItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Address> Address { get; set; }
        public DbSet<Category> Category { get; set; }
        public DbSet<Transactions> Transaction { get; set; }
        public DbSet<OrderHistory> OrderHistories { get; set; }
        public DbSet<UserOtpRequest> UserOtpRequests { get; set; }
        public DbSet<ProductImageBlob> ProductImageBlobs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Users>()
                .HasIndex(u => u.Email);

            modelBuilder.Entity<UserOtpRequest>()
                .HasIndex(x => x.RequestId)
                .IsUnique();

            modelBuilder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UsersId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.Address)
                .WithMany()
                .HasForeignKey(o => o.AddressId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OrderItems>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItem)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OrderItems>()
                .HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Address>()
                .HasOne(a => a.User)
                .WithMany(u => u.Addresses)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Transactions>()
                .HasOne(t => t.Orders)
                .WithMany()
                .HasForeignKey(t => t.OrderId);

            modelBuilder.Entity<OrderHistory>()
                .HasOne(oh => oh.User)
                .WithMany()
                .HasForeignKey(oh => oh.UsersId);

            modelBuilder.Entity<OrderHistory>()
                .HasOne(oh => oh.Address)
                .WithMany()
                .HasForeignKey(oh => oh.AddressId);

            modelBuilder.Entity<Favorite>(e =>
            {
                e.HasKey(x => new { x.UserId, x.ProductId });
                // e.HasOne(x => x.User).WithMany(u => u.Favorites).HasForeignKey(x => x.UserId);
                // e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            });

            modelBuilder.Entity<Product>()
                .HasMany(p => p.Images)
                .WithOne(i => i.Product!)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Favorite>()
                .HasKey(f => new { f.UserId, f.ProductId });


            modelBuilder.Entity<ProductImageBlob>(e =>
            {
                e.ToTable("product_images_blob");
                e.HasKey(x => x.Id);

                e.Property(x => x.FileName)
                    .HasMaxLength(255)
                    .IsRequired();

                e.Property(x => x.ContentType)
                    .HasMaxLength(100)
                    .IsRequired();

                e.Property(x => x.Data)
                    .HasColumnType("LONGBLOB")
                    .IsRequired();

                e.Property(x => x.CreatedAt).HasPrecision(6);


                e.HasIndex(x => new { x.ProductId, x.IsPrimary });
                e.HasIndex(x => new { x.ProductId, x.SortOrder });
            });


        }
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
{
    var utcNow = DateTime.UtcNow;

    foreach (var e in ChangeTracker.Entries<Product>())
    {
        if (e.State == EntityState.Added)
        {
            // ถ้าเพิ่งสร้าง แล้วยังเป็น default (0001-01-01) ให้ตั้งเวลาให้ด้วย
            if (e.Entity.CreatedAt == default) e.Entity.CreatedAt = utcNow;
            e.Entity.UpDatedAt = utcNow;

            // ถ้ามีสต็อกตั้งแต่แรก ให้เปิดขาย
            if (e.Entity.Stock > 0) e.Entity.IsActive = true;
            else e.Entity.IsActive = false;
        }
        else if (e.State == EntityState.Modified)
        {
            // อัปเดตเวลาแก้ไขทุกครั้ง
            e.Entity.UpDatedAt = utcNow;

            // เปิด/ปิดขายอัตโนมัติตามสต็อก
            e.Entity.IsActive = e.Entity.Stock > 0;
        }
    }

    return base.SaveChangesAsync(cancellationToken);
}

// (ออปชั่น) ถ้ามีที่ไหนเรียก SaveChanges() แบบ sync ให้ override ด้วย
public override int SaveChanges()
{
    return SaveChangesAsync().GetAwaiter().GetResult();
}
    }
}
