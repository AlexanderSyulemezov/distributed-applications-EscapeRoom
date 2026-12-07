using EscapeRoomManager.Data;
using EscapeRoomManager.Models;
using EscapeRoomManager.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.Controllers;

public class TeamsController : Controller
{
    private readonly ApplicationDbContext _db;

    public TeamsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        if (!(User.Identity?.IsAuthenticated ?? false)) query = new ListQuery();
        query.Normalize();

        IQueryable<Team> teams = _db.Teams.AsNoTracking();

        if (query.Search1 != null) teams = teams.Where(t => t.Name.Contains(query.Search1));
        if (query.Search2 != null) teams = teams.Where(t => t.CaptainName.Contains(query.Search2));

        teams = (query.Sort, query.Desc) switch
        {
            ("captain", false) => teams.OrderBy(t => t.CaptainName),
            ("captain", true) => teams.OrderByDescending(t => t.CaptainName),
            ("members", false) => teams.OrderBy(t => t.MembersCount),
            ("members", true) => teams.OrderByDescending(t => t.MembersCount),
            ("registered", false) => teams.OrderBy(t => t.RegisteredOn),
            ("registered", true) => teams.OrderByDescending(t => t.RegisteredOn),
            (_, true) => teams.OrderByDescending(t => t.Name),
            _ => teams.OrderBy(t => t.Name)
        };

        var result = await PagedResult<Team>.CreateAsync(teams, query);

        // Оценка на всяка стая, в която отборът е играл (средно от оценките по игрите).
        var teamIds = result.Items.Select(t => t.Id).ToList();
        var rows = await _db.Games.AsNoTracking()
            .Where(g => teamIds.Contains(g.TeamId))
            .GroupBy(g => new { g.TeamId, RoomName = g.Room!.Name })
            .Select(x => new { x.Key.TeamId, x.Key.RoomName, Average = x.Average(g => g.Rating) })
            .ToListAsync();

        ViewBag.RoomRatings = rows
            .GroupBy(x => x.TeamId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.RoomName)
                      .Select(x => new RoomRatingRow { Room = x.RoomName, Average = x.Average })
                      .ToList());

        return View(result);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public IActionResult Create() => View(new Team());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Create(
        [Bind("Name,CaptainName,Email,PhoneNumber,MembersCount,IsRegular,Notes")] Team team)
    {
        if (!ModelState.IsValid) return View(team);

        team.RegisteredOn = DateTime.Now;
        _db.Teams.Add(team);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Отборът е създаден.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var team = await _db.Teams.FindAsync(id);
        return team == null ? NotFound() : View(team);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id, IFormCollection _)
    {
        var team = await _db.Teams.FindAsync(id);
        if (team == null) return NotFound();

        if (await TryUpdateModelAsync(team, "",
                t => t.Name, t => t.CaptainName, t => t.Email, t => t.PhoneNumber,
                t => t.MembersCount, t => t.IsRegular, t => t.Notes)
            && ModelState.IsValid)
        {
            await _db.SaveChangesAsync();
            TempData["Success"] = "Отборът е обновен.";
            return RedirectToAction(nameof(Index));
        }

        return View(team);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var team = await _db.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        return team == null ? NotFound() : View(team);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var team = await _db.Teams.FindAsync(id);
        if (team == null) return RedirectToAction(nameof(Index));

        if (await _db.Games.AnyAsync(g => g.TeamId == id))
        {
            TempData["Error"] = "Отборът не може да бъде изтрит, защото има игри към него.";
            return RedirectToAction(nameof(Index));
        }

        _db.Teams.Remove(team);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Отборът е изтрит.";
        return RedirectToAction(nameof(Index));
    }
}
