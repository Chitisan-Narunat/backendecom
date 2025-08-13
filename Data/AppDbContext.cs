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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>()
            .HasOne(o => o.User) //1 order = 1 user
            .WithMany(u => u.Orders) //1 user many order
            .HasForeignKey(o => o.UsersId) //order fk=userid
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
            .HasOne(o => o.Address) //1 order had 1 address
            .WithMany()
            .HasForeignKey(o => o.AddressId) // order fk=addressid
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Product>()
            .HasOne(p => p.Category) // 1 product 1 category
            .WithMany(c => c.Products)// 1 category had many product
            .HasForeignKey(p => p.CategoryId)//product fk == categoryid
            .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OrderItems>()
            .HasOne(oi => oi.Order) // 1 orderitem มีได้แค่order เดียว
            .WithMany(o => o.OrderItem) // 1 order many orderitem
            .HasForeignKey(oi => oi.OrderId) // orderitem fk = orderid
            .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OrderItems>()
            .HasOne(oi => oi.Product)// 1 orderitem มีได้แค่ product เดียว
            .WithMany()
            .HasForeignKey(oi => oi.ProductId)//orderitem fk = productid
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Address>()
            .HasOne(a => a.User) // address 1 ที่ มีเจ้าของคือuser 1คน
            .WithMany(u => u.Addresses) //user 1 คนมีได้หลายที่อยู่
            .HasForeignKey(a => a.UserId) //address fk = userid
            .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Transactions>()
            .HasOne(t => t.Orders)// 1transaction มี 1 order
            .WithMany()
            .HasForeignKey(t => t.OrderId); //transaction fk = oderid

            modelBuilder.Entity<OrderHistory>()
            .HasOne(oh => oh.User)
            .WithMany()
            .HasForeignKey(oh => oh.UsersId);

            modelBuilder.Entity<OrderHistory>()
            .HasOne(oh => oh.Address)
            .WithMany()
            .HasForeignKey(oh => oh.AddressId);

            

        }
    }
}