using EscapeRoomManager.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.Rooms = await _db.Rooms.CountAsync();
        ViewBag.Teams = await _db.Teams.CountAsync();
        ViewBag.Games = await _db.Games.CountAsync();
        ViewBag.Escaped = await _db.Games.CountAsync(g => g.IsEscaped);
        return View();
    }

    public IActionResult Error() => View();
}
