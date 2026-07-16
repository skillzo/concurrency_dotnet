using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<RoomReadState> RoomReadStates => Set<RoomReadState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Username).HasMaxLength(50);
            e.Property(u => u.Email).HasMaxLength(255);
            e.Property(u => u.PasswordHash).HasMaxLength(500);
        });

        modelBuilder.Entity<Room>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Name).HasMaxLength(100);
            e.Property(r => r.Type).HasDefaultValue(RoomType.Group);
            e.Property(r => r.CreatedAt).HasDefaultValueSql("NOW()");
            e.HasOne(r => r.CreatedBy)
                .WithMany()
                .HasForeignKey(r => r.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RoomMember>(e =>
        {
            e.HasKey(m => new { m.RoomId, m.UserId });
            e.Property(m => m.JoinedAt).HasDefaultValueSql("NOW()");

            e.HasOne(m => m.Room)
                .WithMany(r => r.Members)
                .HasForeignKey(m => m.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(m => m.UserId);
        });

        modelBuilder.Entity<Message>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.Content).HasMaxLength(4000);
            e.Property(m => m.SentAt).HasDefaultValueSql("NOW()");
            e.Property(m => m.DeliveryStatus).HasDefaultValue(DeliveryStatus.Sent);

            e.HasIndex(m => new { m.RoomId, m.SentAt });
            e.HasIndex(m => new { m.RoomId, m.SequenceNumber }).IsUnique();
            e.HasIndex(m => new { m.UserId, m.ClientMessageId }).IsUnique();

            e.HasOne(m => m.Room)
                .WithMany(r => r.Messages)
                .HasForeignKey(m => m.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Sender)
                .WithMany(u => u.Messages)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RoomReadState>(e =>
        {
            e.HasKey(r => new { r.UserId, r.RoomId });

            e.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(r => r.Room)
                .WithMany()
                .HasForeignKey(r => r.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(r => r.LastReadMessage)
                .WithMany()
                .HasForeignKey(r => r.LastReadMessageId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
