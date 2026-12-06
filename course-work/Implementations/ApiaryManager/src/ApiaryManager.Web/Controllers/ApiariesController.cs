using System.Linq.Expressions;
using ApiaryManager.Web.Data;
using ApiaryManager.Web.Infrastructure;
using ApiaryManager.Web.Models;
using ApiaryManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Controllers;

public class ApiariesController : Controller
{
    private readonly ApiaryDbContext _db;

    public static readonly IReadOnlyDictionary<string, Expression<Func<Apiary, object?>>> SortColumns =
        new Dictionary<string, Expression<Func<Apiary, object?>>>
        {
            ["name"] = a => a.Name,
            ["location"] = a => a.Location,
            ["established"] = a => a.EstablishedOn,
            ["area"] = a => a.AreaSqMeters,
            ["organic"] = a => a.IsOrganic,
            ["hives"] = a => a.Hives.Count,
        };

    public ApiariesController(ApiaryDbContext db) => _db = db;

    // Read – достъпно за всички (ниво 0+); търсене/сортиране/странициране – ниво 1+
    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        query = query.ForUser(User);
        var apiaries = _db.Apiaries.Include(a => a.Hives).AsNoTracking().AsQueryable();

        if (query.Search != null)
            apiaries = apiaries.Where(a => a.Name.Contains(query.Search) || a.Location.Contains(query.Search));
        if (query.Filter == "organic")
            apiaries = apiaries.Where(a => a.IsOrganic);
        else if (query.Filter == "conventional")
            apiaries = apiaries.Where(a => !a.IsOrganic);

        apiaries = apiaries.ApplySort(query, SortColumns, "name");

        return View(new ListViewModel<Apiary>
        {
            Items = await PaginatedList<Apiary>.CreateAsync(apiaries, query.Page, query.PageSize),
            Query = query,
            CanQuery = User.Identity?.IsAuthenticated == true,
            CanEdit = User.IsInRole(Roles.Admin),
            FilterOptions = new[]
            {
                new SelectListItem("Всички", ""),
                new SelectListItem("Само биологични", "organic", query.Filter == "organic"),
                new SelectListItem("Само конвенционални", "conventional", query.Filter == "conventional"),
            }
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var apiary = await _db.Apiaries.Include(a => a.Hives).AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        return apiary == null ? NotFound() : View(apiary);
    }

    [Authorize(Roles = Roles.Admin)]
    public IActionResult Create() => View(new Apiary());

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Location,Latitude,Longitude,EstablishedOn,AreaSqMeters,IsOrganic,Notes")] Apiary apiary)
    {
        await ValidateUniqueNameAsync(apiary);
        if (!ModelState.IsValid) return View(apiary);
        _db.Add(apiary);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Пчелинът „{apiary.Name}“ е добавен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var apiary = await _db.Apiaries.FindAsync(id);
        return apiary == null ? NotFound() : View(apiary);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Location,Latitude,Longitude,EstablishedOn,AreaSqMeters,IsOrganic,Notes")] Apiary apiary)
    {
        if (id != apiary.Id) return NotFound();
        if (!await _db.Apiaries.AnyAsync(a => a.Id == id)) return NotFound();
        await ValidateUniqueNameAsync(apiary);
        if (!ModelState.IsValid) return View(apiary);

        _db.Update(apiary);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Пчелинът „{apiary.Name}“ е обновен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var apiary = await _db.Apiaries.Include(a => a.Hives).AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        return apiary == null ? NotFound() : View(apiary);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var apiary = await _db.Apiaries.Include(a => a.Hives).FirstOrDefaultAsync(a => a.Id == id);
        if (apiary == null) return NotFound();
        if (apiary.Hives.Any())
        {
            TempData["Error"] = $"Пчелинът „{apiary.Name}“ има {apiary.Hives.Count} кошера и не може да бъде изтрит. Първо преместете или изтрийте кошерите.";
            return RedirectToAction(nameof(Delete), new { id });
        }
        _db.Apiaries.Remove(apiary);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Пчелинът „{apiary.Name}“ е изтрит.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueNameAsync(Apiary apiary)
    {
        if (await _db.Apiaries.AnyAsync(a => a.Name == apiary.Name && a.Id != apiary.Id))
            ModelState.AddModelError(nameof(Apiary.Name), "Вече има пчелин с това име.");
    }
}
