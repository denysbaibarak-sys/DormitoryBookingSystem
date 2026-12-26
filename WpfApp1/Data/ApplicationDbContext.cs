
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using WpfApp1.Models;

namespace WpfApp1.Data
{
    public class ApplicationDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }

        public DbSet<Role> Roles { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Dormitory> Dormitories { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<DormitoryApplication> Applications { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Resident> Residents { get; set; }
        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json")
                    .Build();

                string connectionString =
                    configuration.GetConnectionString("DefaultConnection")!;

                optionsBuilder.UseSqlServer(connectionString);
            }
        }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");

                entity.HasKey(u => u.UserId);

                entity.Property(u => u.FirstName)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(u => u.LastName)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(u => u.MiddleName)
                    .HasMaxLength(50);

                entity.Property(u => u.Email)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(u => u.Phone)
                    .HasMaxLength(20);

                entity.Property(u => u.Username)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(u => u.PasswordHash)
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(u => u.CreatedAt)
                    .HasColumnType("datetime2");

                entity.HasOne(u => u.Role)
                    .WithMany(r => r.Users)
                    .HasForeignKey(u => u.RoleId);
            });

            
            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles");
                entity.HasKey(r => r.RoleId);

                entity.Property(r => r.RoleName)
                    .HasMaxLength(30)
                    .IsRequired();
            });

            
            modelBuilder.Entity<Student>(entity =>
            {
                entity.ToTable("Students");
                entity.HasKey(s => s.StudentId);

                entity.HasOne(s => s.User)
                    .WithOne(u => u.Student)
                    .HasForeignKey<Student>(s => s.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            
            modelBuilder.Entity<Dormitory>(entity =>
            {
                entity.ToTable("Dormitories");
                entity.HasKey(d => d.DormitoryId);
            });

            
            modelBuilder.Entity<Room>(entity =>
            {
                entity.ToTable("Rooms");
                entity.HasKey(r => r.RoomId);

                entity.HasOne(r => r.Dormitory)
                    .WithMany(d => d.Rooms)
                    .HasForeignKey(r => r.DormitoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            
            modelBuilder.Entity<DormitoryApplication>(entity =>
            {
                entity.ToTable("Applications");
                entity.HasKey(a => a.ApplicationId);

                entity.HasOne<Student>()
                    .WithMany()
                    .HasForeignKey(a => a.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Room>()
                    .WithMany()
                    .HasForeignKey(a => a.RoomId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            
            modelBuilder.Entity<Booking>(entity =>
            {
                entity.ToTable("Bookings");
                entity.HasKey(b => b.BookingId);

                entity.HasOne<DormitoryApplication>()
                    .WithMany()
                    .HasForeignKey(b => b.ApplicationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Room>()
                    .WithMany()
                    .HasForeignKey(b => b.RoomId)
                    .OnDelete(DeleteBehavior.Restrict);
            });


            
            modelBuilder.Entity<Resident>(entity =>
            {
                entity.ToTable("Residents");

                entity.HasKey(r => r.ResidentId);

                entity.Property(r => r.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.HasOne(r => r.Student)
                    .WithMany()
                    .HasForeignKey(r => r.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Booking)
                    .WithMany()
                    .HasForeignKey(r => r.BookingId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Room)
                    .WithMany()
                    .HasForeignKey(r => r.RoomId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(r => r.BookingId)
                    .IsUnique()
                    .HasFilter("[BookingId] IS NOT NULL");

                entity.HasIndex(r => new
                {
                    r.RoomId,
                    r.Status
                });
            });

        }

    }
}


