using System.Linq.Expressions;
using ApiaryManager.Web.Data;
using ApiaryManager.Web.Infrastructure;
using ApiaryManager.Web.Models;
using ApiaryManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Controllers;

public class HivesController : Controller
{
    private readonly ApiaryDbContext _db;
    private readonly IPhotoService _photos;

    public static readonly IReadOnlyDictionary<string, Expression<Func<Hive, object?>>> SortColumns =
        new Dictionary<string, Expression<Func<Hive, object?>>>
        {
            ["code"] = h => h.Code,
            ["type"] = h => h.HiveType,
            ["breed"] = h => h.QueenBreed,
            ["queenYear"] = h => h.QueenYear,
            ["frames"] = h => h.FramesCount,
            ["installed"] = h => h.InstalledOn,
            ["active"] = h => h.IsActive,
            ["apiary"] = h => h.Apiary!.Name,
        };

    public HivesController(ApiaryDbContext db, IPhotoService photos)
    {
        _db = db;
        _photos = photos;
    }

    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        query = query.ForUser(User);
        var hives = _db.Hives.Include(h => h.Apiary).AsNoTracking().AsQueryable();

        if (query.Search != null)
            hives = hives.Where(h => h.Code.Contains(query.Search) || (h.QueenBreed != null && h.QueenBreed.Contains(query.Search)));
        if (int.TryParse(query.Filter, out var type))
            hives = hives.Where(h => (int)h.HiveType == type);
        if (query.RefId.HasValue)
            hives = hives.Where(h => h.ApiaryId == query.RefId);

        hives = hives.ApplySort(query, SortColumns, "code");

        return View(new ListViewModel<Hive>
        {
            Items = await PaginatedList<Hive>.CreateAsync(hives, query.Page, query.PageSize),
            Query = query,
            CanQuery = User.Identity?.IsAuthenticated == true,
            CanEdit = User.IsInRole(Roles.Admin),
            FilterOptions = SelectLists.Enum<HiveType>(query.Filter, "Всички типове"),
            RefOptions = await SelectLists.ApiariesAsync(_db, query.RefId, "Всички пчелини")
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var hive = await _db.Hives
            .Include(h => h.Apiary)
            .Include(h => h.Inspections.OrderByDescending(i => i.InspectionDate).Take(5))
            .Include(h => h.Harvests.OrderByDescending(x => x.HarvestDate).Take(5))
            .AsNoTracking().AsSplitQuery()
            .FirstOrDefaultAsync(h => h.Id == id);
        return hive == null ? NotFound() : View(hive);
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(int? apiaryId)
    {
        await LoadListsAsync(apiaryId);
        return View(new Hive { ApiaryId = apiaryId ?? 0 });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Code,HiveType,QueenBreed,QueenYear,FramesCount,InstalledOn,IsActive,ApiaryId")] Hive hive,
        IFormFile? photo)
    {
        await ValidateAsync(hive, photo);
        if (!ModelState.IsValid)
        {
            await LoadListsAsync(hive.ApiaryId);
            return View(hive);
        }

        if (photo is { Length: > 0 })
            hive.PhotoPath = await _photos.SaveAsync(photo);

        _db.Add(hive);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Кошер {hive.Code} е добавен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var hive = await _db.Hives.FindAsync(id);
        if (hive == null) return NotFound();
        await LoadListsAsync(hive.ApiaryId);
        return View(hive);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Code,HiveType,QueenBreed,QueenYear,FramesCount,InstalledOn,IsActive,ApiaryId")] Hive input,
        IFormFile? photo, bool removePhoto = false)
    {
        if (id != input.Id) return NotFound();
        var hive = await _db.Hives.FindAsync(id);
        if (hive == null) return NotFound();

        await ValidateAsync(input, photo);
        if (!ModelState.IsValid)
        {
            input.PhotoPath = hive.PhotoPath;
            await LoadListsAsync(input.ApiaryId);
            return View(input);
        }

        hive.Code = input.Code;
        hive.HiveType = input.HiveType;
        hive.QueenBreed = input.QueenBreed;
        hive.QueenYear = input.QueenYear;
        hive.FramesCount = input.FramesCount;
        hive.InstalledOn = input.InstalledOn;
        hive.IsActive = input.IsActive;
        hive.ApiaryId = input.ApiaryId;

        if (removePhoto || photo is { Length: > 0 })
        {
            _photos.Delete(hive.PhotoPath);
            hive.PhotoPath = null;
        }
        if (photo is { Length: > 0 })
            hive.PhotoPath = await _photos.SaveAsync(photo);

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Кошер {hive.Code} е обновен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var hive = await _db.Hives.Include(h => h.Apiary).Include(h => h.Inspections).Include(h => h.Harvests)
            .AsNoTracking().AsSplitQuery().FirstOrDefaultAsync(h => h.Id == id);
        return hive == null ? NotFound() : View(hive);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hive = await _db.Hives.FindAsync(id);
        if (hive == null) return NotFound();
        _photos.Delete(hive.PhotoPath);
        _db.Hives.Remove(hive); // прегледите и добивите се изтриват каскадно
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Кошер {hive.Code} е изтрит.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAsync(Hive hive, IFormFile? photo)
    {
        if (await _db.Hives.AnyAsync(h => h.Code == hive.Code && h.Id != hive.Id))
            ModelState.AddModelError(nameof(Hive.Code), "Вече има кошер с този код.");
        if (hive.ApiaryId > 0 && !await _db.Apiaries.AnyAsync(a => a.Id == hive.ApiaryId))
            ModelState.AddModelError(nameof(Hive.ApiaryId), "Избраният пчелин не съществува.");
        var photoError = _photos.Validate(photo);
        if (photoError != null)
            ModelState.AddModelError("photo", photoError);
    }

    private async Task LoadListsAsync(int? apiaryId)
    {
        ViewBag.Apiaries = await SelectLists.ApiariesAsync(_db, apiaryId, "-- изберете пчелин --");
        ViewBag.HiveTypes = SelectLists.Enum<HiveType>(null);
    }
}
