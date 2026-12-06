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

public class InspectionsController : Controller
{
    private readonly ApiaryDbContext _db;

    public static readonly IReadOnlyDictionary<string, Expression<Func<Inspection, object?>>> SortColumns =
        new Dictionary<string, Expression<Func<Inspection, object?>>>
        {
            ["date"] = i => i.InspectionDate,
            ["hive"] = i => i.Hive!.Code,
            ["inspector"] = i => i.Inspector,
            ["strength"] = i => i.ColonyStrength,
            ["temperature"] = i => i.TemperatureC,
            ["queen"] = i => i.QueenSeen,
            ["disease"] = i => i.DiseaseDetected,
        };

    public InspectionsController(ApiaryDbContext db) => _db = db;

    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        query = query.ForUser(User);
        if (User.Identity?.IsAuthenticated != true) query.Desc = true; // най-новите първо и за гости
        var inspections = _db.Inspections.Include(i => i.Hive).ThenInclude(h => h!.Apiary).AsNoTracking().AsQueryable();

        if (query.Search != null)
            inspections = inspections.Where(i => i.Inspector.Contains(query.Search)
                                              || i.Hive!.Code.Contains(query.Search)
                                              || (i.DiseaseDetected != null && i.DiseaseDetected.Contains(query.Search)));
        inspections = query.Filter switch
        {
            "disease" => inspections.Where(i => i.DiseaseDetected != null && i.DiseaseDetected != ""),
            "healthy" => inspections.Where(i => i.DiseaseDetected == null || i.DiseaseDetected == ""),
            "noqueen" => inspections.Where(i => !i.QueenSeen),
            "weak" => inspections.Where(i => i.ColonyStrength <= 4),
            _ => inspections
        };
        if (query.RefId.HasValue)
            inspections = inspections.Where(i => i.HiveId == query.RefId);

        inspections = inspections.ApplySort(query, SortColumns, "date");

        return View(new ListViewModel<Inspection>
        {
            Items = await PaginatedList<Inspection>.CreateAsync(inspections, query.Page, query.PageSize),
            Query = query,
            CanQuery = User.Identity?.IsAuthenticated == true,
            CanEdit = User.IsInRole(Roles.Admin),
            FilterOptions = new[]
            {
                new SelectListItem("Всички прегледи", ""),
                new SelectListItem("С открито заболяване", "disease", query.Filter == "disease"),
                new SelectListItem("Без заболяване", "healthy", query.Filter == "healthy"),
                new SelectListItem("Не е видяна майка", "noqueen", query.Filter == "noqueen"),
                new SelectListItem("Слабо семейство (≤ 4)", "weak", query.Filter == "weak"),
            },
            RefOptions = await SelectLists.HivesAsync(_db, query.RefId, "Всички кошери")
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var inspection = await _db.Inspections.Include(i => i.Hive).ThenInclude(h => h!.Apiary)
            .AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        return inspection == null ? NotFound() : View(inspection);
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(int? hiveId)
    {
        await LoadListsAsync(hiveId);
        return View(new Inspection { HiveId = hiveId ?? 0, Inspector = User.Identity?.Name ?? "" });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("HiveId,InspectionDate,Inspector,ColonyStrength,TemperatureC,QueenSeen,DiseaseDetected,Notes")] Inspection inspection)
    {
        await ValidateAsync(inspection);
        if (!ModelState.IsValid)
        {
            await LoadListsAsync(inspection.HiveId);
            return View(inspection);
        }
        _db.Add(inspection);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Прегледът е добавен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var inspection = await _db.Inspections.FindAsync(id);
        if (inspection == null) return NotFound();
        await LoadListsAsync(inspection.HiveId);
        return View(inspection);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,HiveId,InspectionDate,Inspector,ColonyStrength,TemperatureC,QueenSeen,DiseaseDetected,Notes")] Inspection inspection)
    {
        if (id != inspection.Id) return NotFound();
        if (!await _db.Inspections.AnyAsync(i => i.Id == id)) return NotFound();
        await ValidateAsync(inspection);
        if (!ModelState.IsValid)
        {
            await LoadListsAsync(inspection.HiveId);
            return View(inspection);
        }
        _db.Update(inspection);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Прегледът е обновен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var inspection = await _db.Inspections.Include(i => i.Hive).AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        return inspection == null ? NotFound() : View(inspection);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var inspection = await _db.Inspections.FindAsync(id);
        if (inspection == null) return NotFound();
        _db.Inspections.Remove(inspection);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Прегледът е изтрит.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAsync(Inspection inspection)
    {
        if (inspection.InspectionDate.Date > DateTime.Today)
            ModelState.AddModelError(nameof(Inspection.InspectionDate), "Датата на прегледа не може да е в бъдещето.");
        if (inspection.HiveId > 0 && !await _db.Hives.AnyAsync(h => h.Id == inspection.HiveId))
            ModelState.AddModelError(nameof(Inspection.HiveId), "Избраният кошер не съществува.");
    }

    private async Task LoadListsAsync(int? hiveId) =>
        ViewBag.Hives = await SelectLists.HivesAsync(_db, hiveId, "-- изберете кошер --");
}
