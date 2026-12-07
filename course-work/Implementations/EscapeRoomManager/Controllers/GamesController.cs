using EscapeRoomManager.Data;
using EscapeRoomManager.Models;
using EscapeRoomManager.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.Controllers;

public class GamesController : Controller
{
    private readonly ApplicationDbContext _db;

    public GamesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        if (!(User.Identity?.IsAuthenticated ?? false)) query = new ListQuery();
        query.Normalize();

        IQueryable<Game> games = _db.Games.AsNoTracking().Include(g => g.Room).Include(g => g.Team);

        if (query.Search1 != null) games = games.Where(g => g.Room!.Name.Contains(query.Search1));
        if (query.Search2 != null) games = games.Where(g => g.Team!.Name.Contains(query.Search2));

        games = (query.Sort, query.Desc) switch
        {
            ("room", false) => games.OrderBy(g => g.Room!.Name),
            ("room", true) => games.OrderByDescending(g => g.Room!.Name),
            ("team", false) => games.OrderBy(g => g.Team!.Name),
            ("team", true) => games.OrderByDescending(g => g.Team!.Name),
            ("players", false) => games.OrderBy(g => g.PlayersCount),
            ("players", true) => games.OrderByDescending(g => g.PlayersCount),
            ("price", false) => games.OrderBy(g => g.TotalPrice),
            ("price", true) => games.OrderByDescending(g => g.TotalPrice),
            ("hints", false) => games.OrderBy(g => g.HintsUsed),
            ("hints", true) => games.OrderByDescending(g => g.HintsUsed),
            ("start", false) => games.OrderBy(g => g.StartTime),
            _ => games.OrderByDescending(g => g.StartTime)
        };

        return View(await PagedResult<Game>.CreateAsync(games, query));
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new Game());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Create(
        [Bind("RoomId,TeamId,StartTime,PlayersCount,CompletionTimeMinutes,IsEscaped,HintsUsed,Rating,Notes")] Game game)
    {
        var room = await ValidateGameAsync(game);

        if (ModelState.IsValid && room != null)
        {
            game.TotalPrice = room.PricePerPerson * game.PlayersCount;
            _db.Games.Add(game);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Играта е създадена.";
            return RedirectToAction(nameof(Index));
        }

        await LoadListsAsync();
        return View(game);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var game = await _db.Games.FindAsync(id);
        if (game == null) return NotFound();
        await LoadListsAsync();
        return View(game);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id, IFormCollection _)
    {
        var game = await _db.Games.FindAsync(id);
        if (game == null) return NotFound();

        await TryUpdateModelAsync(game, "",
            g => g.RoomId, g => g.TeamId, g => g.StartTime, g => g.PlayersCount,
            g => g.CompletionTimeMinutes, g => g.IsEscaped, g => g.HintsUsed, g => g.Rating, g => g.Notes);

        var room = await ValidateGameAsync(game);

        if (ModelState.IsValid && room != null)
        {
            game.TotalPrice = room.PricePerPerson * game.PlayersCount;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Играта е обновена.";
            return RedirectToAction(nameof(Index));
        }

        await LoadListsAsync();
        return View(game);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var game = await _db.Games.AsNoTracking()
            .Include(g => g.Room).Include(g => g.Team)
            .FirstOrDefaultAsync(g => g.Id == id);
        return game == null ? NotFound() : View(game);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var game = await _db.Games.FindAsync(id);
        if (game != null)
        {
            _db.Games.Remove(game);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Играта е изтрита.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<Room?> ValidateGameAsync(Game game)
    {
        var room = await _db.Rooms.FindAsync(game.RoomId);
        if (room == null)
        {
            ModelState.AddModelError(nameof(Game.RoomId), "Изберете валидна стая.");
        }
        else
        {
            if (game.PlayersCount > room.MaxPlayers)
                ModelState.AddModelError(nameof(Game.PlayersCount), $"Тази стая побира най-много {room.MaxPlayers} играчи.");
            if (game.CompletionTimeMinutes > room.DurationMinutes)
                ModelState.AddModelError(nameof(Game.CompletionTimeMinutes), $"Времето не може да надвишава {room.DurationMinutes} минути.");
        }

        if (!await _db.Teams.AnyAsync(t => t.Id == game.TeamId))
            ModelState.AddModelError(nameof(Game.TeamId), "Изберете валиден отбор.");

        if (game.IsEscaped && game.CompletionTimeMinutes == null)
            ModelState.AddModelError(nameof(Game.CompletionTimeMinutes), "Въведете време, когато отборът е избягал.");

        return room;
    }

    private async Task LoadListsAsync()
    {
        ViewBag.Rooms = new SelectList(await _db.Rooms.AsNoTracking().OrderBy(r => r.Name).ToListAsync(), "Id", "Name");
        ViewBag.Teams = new SelectList(await _db.Teams.AsNoTracking().OrderBy(t => t.Name).ToListAsync(), "Id", "Name");
    }
}
