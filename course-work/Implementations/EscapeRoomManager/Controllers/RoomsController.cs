using EscapeRoomManager.Data;
using EscapeRoomManager.Models;
using EscapeRoomManager.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.Controllers;

public class RoomsController : Controller
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxImageBytes = 2 * 1024 * 1024;

    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    public RoomsController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // Ниво 0 (гост) вижда само първата страница; търсенето/сортирането/странирането са за регистрирани.
    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        if (!(User.Identity?.IsAuthenticated ?? false)) query = new ListQuery();
        query.Normalize();

        IQueryable<Room> rooms = _db.Rooms.AsNoTracking();

        if (query.Search1 != null) rooms = rooms.Where(r => r.Name.Contains(query.Search1));
        if (query.Search2 != null) rooms = rooms.Where(r => r.Theme.Contains(query.Search2));

        rooms = (query.Sort, query.Desc) switch
        {
            ("theme", false) => rooms.OrderBy(r => r.Theme),
            ("theme", true) => rooms.OrderByDescending(r => r.Theme),
            ("difficulty", false) => rooms.OrderBy(r => r.DifficultyLevel),
            ("difficulty", true) => rooms.OrderByDescending(r => r.DifficultyLevel),
            ("price", false) => rooms.OrderBy(r => r.PricePerPerson),
            ("price", true) => rooms.OrderByDescending(r => r.PricePerPerson),
            ("players", false) => rooms.OrderBy(r => r.MaxPlayers),
            ("players", true) => rooms.OrderByDescending(r => r.MaxPlayers),
            (_, true) => rooms.OrderByDescending(r => r.Name),
            _ => rooms.OrderBy(r => r.Name)
        };

        var result = await PagedResult<Room>.CreateAsync(rooms, query);

        // Заетост: първата предстояща игра за всяка стая от текущата страница.
        var now = DateTime.Now;
        var roomIds = result.Items.Select(r => r.Id).ToList();
        ViewBag.NextGames = await _db.Games.AsNoTracking()
            .Where(g => g.StartTime > now && roomIds.Contains(g.RoomId))
            .GroupBy(g => g.RoomId)
            .Select(x => new { RoomId = x.Key, Next = x.Min(g => g.StartTime) })
            .ToDictionaryAsync(x => x.RoomId, x => x.Next);

        // Колко игри има всяка стая (стая без игри още не е пробвана).
        ViewBag.GamesCount = await _db.Games.AsNoTracking()
            .Where(g => roomIds.Contains(g.RoomId))
            .GroupBy(g => g.RoomId)
            .Select(x => new { RoomId = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.RoomId, x => x.Count);

        return View(result);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public IActionResult Create() => View(new Room());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,Theme,DifficultyLevel,MaxPlayers,DurationMinutes,PricePerPerson,IsActive")] Room room,
        IFormFile? imageFile)
    {
        var imagePath = await SaveImageAsync(imageFile);

        if (ModelState.IsValid)
        {
            room.CreatedOn = DateTime.Now;
            room.ImagePath = imagePath;
            _db.Rooms.Add(room);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Стаята е създадена.";
            return RedirectToAction(nameof(Index));
        }

        DeleteImage(imagePath);
        return View(room);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        return room == null ? NotFound() : View(room);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Edit(int id, IFormFile? imageFile)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room == null) return NotFound();

        var imagePath = await SaveImageAsync(imageFile);

        if (await TryUpdateModelAsync(room, "",
                r => r.Name, r => r.Description, r => r.Theme, r => r.DifficultyLevel,
                r => r.MaxPlayers, r => r.DurationMinutes, r => r.PricePerPerson, r => r.IsActive)
            && ModelState.IsValid)
        {
            if (imagePath != null)
            {
                DeleteImage(room.ImagePath);
                room.ImagePath = imagePath;
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Стаята е обновена.";
            return RedirectToAction(nameof(Index));
        }

        DeleteImage(imagePath);
        return View(room);
    }

    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        return room == null ? NotFound() : View(room);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRole)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room == null) return RedirectToAction(nameof(Index));

        if (await _db.Games.AnyAsync(g => g.RoomId == id))
        {
            TempData["Error"] = "Стаята не може да бъде изтрита, защото има игри към нея.";
            return RedirectToAction(nameof(Index));
        }

        DeleteImage(room.ImagePath);
        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Стаята е изтрита.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> SaveImageAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            ModelState.AddModelError("imageFile", "Позволени формати: JPG, PNG, WEBP.");
            return null;
        }

        if (file.Length > MaxImageBytes)
        {
            ModelState.AddModelError("imageFile", "Снимката може да е до 2 MB.");
            return null;
        }

        if (!await HasValidSignatureAsync(file, ext))
        {
            ModelState.AddModelError("imageFile", "Файлът не е валидна снимка.");
            return null;
        }

        var folder = Path.Combine(_env.WebRootPath, "uploads", "rooms");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        await using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);
        return $"/uploads/rooms/{fileName}";
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string ext)
    {
        var header = new byte[12];
        await using var s = file.OpenReadStream();
        var read = await s.ReadAsync(header.AsMemory(0, 12));
        if (read < 12) return false;

        return ext switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                       && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
            _ => false
        };
    }

    private void DeleteImage(string? relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return;
        var full = Path.Combine(_env.WebRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
    }
}
