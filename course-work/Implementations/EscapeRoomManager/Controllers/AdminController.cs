using EscapeRoomManager.Data;
using EscapeRoomManager.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EscapeRoomManager.Controllers;

/// <summary>Управление на правата (само за администратори).</summary>
[Authorize(Roles = SeedData.AdminRole)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Users([FromQuery] ListQuery query)
    {
        query.Normalize();

        var adminRoleId = await _db.Roles
            .Where(r => r.Name == SeedData.AdminRole)
            .Select(r => r.Id)
            .FirstAsync();

        var adminIds = _db.UserRoles.Where(ur => ur.RoleId == adminRoleId).Select(ur => ur.UserId);

        IQueryable<IdentityUser> users = _db.Users.AsNoTracking();

        // Критерий 1: имейл; критерий 2: роля ("admin" или "user").
        if (query.Search1 != null)
            users = users.Where(u => u.Email!.Contains(query.Search1));
        if (query.Search2 != null)
        {
            var wantAdmin = query.Search2.Equals("admin", StringComparison.OrdinalIgnoreCase);
            users = users.Where(u => adminIds.Contains(u.Id) == wantAdmin);
        }

        users = query.Desc ? users.OrderByDescending(u => u.Email) : users.OrderBy(u => u.Email);

        var rows = users.Select(u => new UserRow
        {
            Id = u.Id,
            Email = u.Email ?? u.UserName ?? "",
            IsAdmin = adminIds.Contains(u.Id)
        });

        return View(await PagedResult<UserRow>.CreateAsync(rows, query));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAdmin(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Не можете да променяте собствените си права.";
            return RedirectToAction(nameof(Users));
        }

        if (await _userManager.IsInRoleAsync(user, SeedData.AdminRole))
        {
            await _userManager.RemoveFromRoleAsync(user, SeedData.AdminRole);
            TempData["Success"] = $"{user.Email} вече е обикновен потребител.";
        }
        else
        {
            await _userManager.AddToRoleAsync(user, SeedData.AdminRole);
            TempData["Success"] = $"{user.Email} вече е администратор.";
        }

        return RedirectToAction(nameof(Users));
    }
}
