using EscapeRoomManager.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.Data;

public static class SeedData
{
    public const string AdminRole = "Admin";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var config = services.GetRequiredService<IConfiguration>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        await db.Database.EnsureCreatedAsync();

        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            await roleManager.CreateAsync(new IdentityRole(AdminRole));
        }

        var adminEmail = config["SeedAdmin:Email"] ?? "admin@escape.local";
        var adminPassword = config["SeedAdmin:Password"] ?? "Admin123!";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new IdentityUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, AdminRole);
            }
        }

        if (await db.Rooms.AnyAsync())
        {
            return;
        }

        var rooms = new List<Room>
        {
            new() { Name = "Тайната на фараона", Theme = "Египет", DifficultyLevel = 3, MaxPlayers = 6, DurationMinutes = 60, PricePerPerson = 12.00m, IsActive = true, CreatedOn = DateTime.Now.AddMonths(-8) },
            new() { Name = "Лабораторията", Theme = "Научна фантастика", DifficultyLevel = 4, MaxPlayers = 5, DurationMinutes = 60, PricePerPerson = 13.00m, IsActive = true, CreatedOn = DateTime.Now.AddMonths(-6) },
            new() { Name = "Замъкът на вампира", Theme = "Ужаси", DifficultyLevel = 5, MaxPlayers = 8, DurationMinutes = 75, PricePerPerson = 15.00m, IsActive = true, CreatedOn = DateTime.Now.AddMonths(-4) },
            new() { Name = "Банков обир", Theme = "Крадци", DifficultyLevel = 2, MaxPlayers = 6, DurationMinutes = 60, PricePerPerson = 10.00m, IsActive = true, CreatedOn = DateTime.Now.AddMonths(-2) },
            new() { Name = "Подводница Нептун", Theme = "Приключение", DifficultyLevel = 3, MaxPlayers = 6, DurationMinutes = 60, PricePerPerson = 12.00m, IsActive = false, CreatedOn = DateTime.Now.AddMonths(-1) }
        };

        var teams = new List<Team>
        {
            new() { Name = "Тези", CaptainName = "Иван Саламов", Email = "ivan@example.com", PhoneNumber = "+359888111222", MembersCount = 4, IsRegular = true, RegisteredOn = DateTime.Now.AddMonths(-7), Notes = "Редовни клиенти." },
            new() { Name = "Онези", CaptainName = "Мария Луканкова", Email = "maria@example.com", PhoneNumber = "+359888333444", MembersCount = 5, IsRegular = true, RegisteredOn = DateTime.Now.AddMonths(-5) },
            new() { Name = "Другите", CaptainName = "Даниел Нерсесян", Email = "daniel@example.com", MembersCount = 3, IsRegular = false, RegisteredOn = DateTime.Now.AddMonths(-3) },
        new() { Name = "Четвъртите", CaptainName = "Красимира Йорджев", Email = "krasimira@example.com", PhoneNumber = "+359888555666", MembersCount = 6, IsRegular = false, RegisteredOn = DateTime.Now.AddMonths(-1) }
        };

        db.Rooms.AddRange(rooms);
        db.Teams.AddRange(teams);
        await db.SaveChangesAsync();

        var games = new List<Game>
        {
            MakeGame(rooms[0], teams[0], DateTime.Now.AddDays(-20).Date.AddHours(18), 4, 52, true, 2, 9.0),
            MakeGame(rooms[1], teams[1], DateTime.Now.AddDays(-15).Date.AddHours(19), 5, null, false, 5, 6.5),
            MakeGame(rooms[2], teams[3], DateTime.Now.AddDays(-10).Date.AddHours(20), 6, 71, true, 3, 8.5),
            MakeGame(rooms[3], teams[2], DateTime.Now.AddDays(-7).Date.AddHours(17), 3, 48, true, 0, 7.5),
            MakeGame(rooms[0], teams[1], DateTime.Now.AddDays(-3).Date.AddHours(18), 5, null, false, 4, 7.0),
            MakeGame(rooms[3], teams[0], DateTime.Now.AddDays(5).Date.AddHours(18), 4, null, false, 0, null)
        };

        db.Games.AddRange(games);
        await db.SaveChangesAsync();
    }

    private static Game MakeGame(Room room, Team team, DateTime start, int players, int? minutes, bool escaped, int hints, double? rating) => new()
    {
        RoomId = room.Id,
        TeamId = team.Id,
        StartTime = start,
        PlayersCount = players,
        TotalPrice = room.PricePerPerson * players,
        CompletionTimeMinutes = minutes,
        IsEscaped = escaped,
        HintsUsed = hints,
        Rating = rating
    };
}
