using EscapeRoomManager.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Game> Games => Set<Game>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Game>()
            .HasOne(g => g.Room)
            .WithMany(r => r.Games)
            .HasForeignKey(g => g.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Game>()
            .HasOne(g => g.Team)
            .WithMany(t => t.Games)
            .HasForeignKey(g => g.TeamId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
