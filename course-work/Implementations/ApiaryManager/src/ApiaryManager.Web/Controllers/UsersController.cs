using System.Linq.Expressions;
using ApiaryManager.Web.Data;
using ApiaryManager.Web.Infrastructure;
using ApiaryManager.Web.Models;
using ApiaryManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Controllers;

/// <summary>Изглед за управление на правата – достъпен само за администратори.</summary>
[Authorize(Roles = Roles.Admin)]
public class UsersController : Controller
{
    private readonly ApiaryDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    private static readonly IReadOnlyDictionary<string, Expression<Func<UserRowViewModel, object?>>> SortColumns =
        new Dictionary<string, Expression<Func<UserRowViewModel, object?>>>
        {
            ["name"] = u => u.FullName,
            ["email"] = u => u.Email,
            ["registered"] = u => u.RegisteredOn,
            ["role"] = u => u.Role,
        };

    public UsersController(ApiaryDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        query = query.ForUser(User);

        var users = from u in _db.Users
                    select new UserRowViewModel
                    {
                        Id = u.Id,
                        FullName = u.FullName,
                        Email = u.Email ?? "",
                        RegisteredOn = u.RegisteredOn,
                        LockoutEnd = u.LockoutEnd,
                        Role = (from ur in _db.UserRoles
                                join r in _db.Roles on ur.RoleId equals r.Id
                                where ur.UserId == u.Id
                                select r.Name).FirstOrDefault()
                    };

        if (query.Search != null)
            users = users.Where(u => u.FullName.Contains(query.Search) || u.Email.Contains(query.Search));
        if (query.Filter != null)
            users = users.Where(u => u.Role == query.Filter);

        users = users.ApplySort(query, SortColumns, "name");

        return View(new ListViewModel<UserRowViewModel>
        {
            Items = await PaginatedList<UserRowViewModel>.CreateAsync(users, query.Page, query.PageSize),
            Query = query,
            CanQuery = true,
            CanEdit = true,
            FilterOptions = RoleOptions(query.Filter)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        var roles = await _userManager.GetRolesAsync(user);
        ViewBag.Roles = RoleOptions(roles.FirstOrDefault(), includeAll: false);
        return View(new EditUserRoleViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? "",
            Role = roles.FirstOrDefault() ?? Roles.User,
            IsLockedOut = await _userManager.IsLockedOutAsync(user)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserRoleViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user == null) return NotFound();

        if (!Roles.All.Contains(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Невалидна роля.");
        if (user.Id == _userManager.GetUserId(User) && (model.Role != Roles.Admin || model.IsLockedOut))
            ModelState.AddModelError(string.Empty, "Не можете да премахнете собствените си администраторски права или да блокирате себе си.");

        if (!ModelState.IsValid)
        {
            ViewBag.Roles = RoleOptions(model.Role, includeAll: false);
            model.FullName = user.FullName;
            model.Email = user.Email ?? "";
            return View(model);
        }

        var current = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, current);
        await _userManager.AddToRoleAsync(user, model.Role);

        await _userManager.SetLockoutEnabledAsync(user, true);
        await _userManager.SetLockoutEndDateAsync(user, model.IsLockedOut ? DateTimeOffset.MaxValue : null);
        await _userManager.UpdateSecurityStampAsync(user); // принуждава повторно влизане с новите права

        TempData["Success"] = $"Правата на {user.Email} са обновени.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        var roles = await _userManager.GetRolesAsync(user);
        return View(new UserRowViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? "",
            RegisteredOn = user.RegisteredOn,
            Role = roles.FirstOrDefault(),
            LockoutEnd = user.LockoutEnd
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Не можете да изтриете собствения си акаунт.";
            return RedirectToAction(nameof(Index));
        }
        await _userManager.DeleteAsync(user);
        TempData["Success"] = $"Потребителят {user.Email} е изтрит.";
        return RedirectToAction(nameof(Index));
    }

    private static IEnumerable<SelectListItem> RoleOptions(string? selected, bool includeAll = true)
    {
        var items = Roles.All.Select(r => new SelectListItem(Roles.DisplayName(r), r, r == selected)).ToList();
        if (includeAll) items.Insert(0, new SelectListItem("Всички роли", "", selected == null));
        return items;
    }
}
