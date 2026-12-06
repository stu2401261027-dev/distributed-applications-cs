using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using ApiaryManager.Web.Data;
using ApiaryManager.Web.Infrastructure;
using ApiaryManager.Web.Models;
using ApiaryManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Controllers;

/// <summary>Добиви на мед (таблица HoneyHarvests).</summary>
public class HarvestsController : Controller
{
    private readonly ApiaryDbContext _db;

    public static readonly IReadOnlyDictionary<string, Expression<Func<HoneyHarvest, object?>>> SortColumns =
        new Dictionary<string, Expression<Func<HoneyHarvest, object?>>>
        {
            ["date"] = x => x.HarvestDate,
            ["hive"] = x => x.Hive!.Code,
            ["type"] = x => x.HoneyType,
            ["quantity"] = x => x.QuantityKg,
            ["moisture"] = x => x.MoisturePercent,
            ["price"] = x => x.PricePerKg,
            ["sold"] = x => x.IsSold,
        };

    public HarvestsController(ApiaryDbContext db) => _db = db;

    public async Task<IActionResult> Index([FromQuery] ListQuery query)
    {
        query = query.ForUser(User);
        if (User.Identity?.IsAuthenticated != true) query.Desc = true;

        var harvests = Filter(query);
        harvests = harvests.ApplySort(query, SortColumns, "date");

        return View(new ListViewModel<HoneyHarvest>
        {
            Items = await PaginatedList<HoneyHarvest>.CreateAsync(harvests, query.Page, query.PageSize),
            Query = query,
            CanQuery = User.Identity?.IsAuthenticated == true,
            CanEdit = User.IsInRole(Roles.Admin),
            FilterOptions = SelectLists.Enum<HoneyType>(query.Filter, "Всички видове мед"),
            RefOptions = await SelectLists.ApiariesAsync(_db, query.RefId, "Всички пчелини")
        });
    }

    /// <summary>Експорт на филтрираните добиви в CSV (ниво 1+).</summary>
    [Authorize]
    public async Task<IActionResult> ExportCsv([FromQuery] ListQuery query)
    {
        query = query.ForUser(User);
        var rows = await Filter(query).ApplySort(query, SortColumns, "date").ToListAsync();

        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("Дата;Кошер;Пчелин;Вид мед;Количество (кг);Влажност (%);Цена/кг;Стойност;Продаден");
        foreach (var x in rows)
            sb.AppendLine(string.Join(';',
                x.HarvestDate.ToString("yyyy-MM-dd"), x.Hive!.Code, Csv(x.Hive.Apiary!.Name), x.HoneyType.DisplayName(),
                x.QuantityKg.ToString(inv), x.MoisturePercent.ToString(inv), x.PricePerKg.ToString(inv),
                x.TotalValue.ToString(inv), x.IsSold ? "да" : "не"));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"dobivi-{DateTime.Today:yyyy-MM-dd}.csv");
    }

    public async Task<IActionResult> Details(int id)
    {
        var harvest = await _db.HoneyHarvests.Include(x => x.Hive).ThenInclude(h => h!.Apiary)
            .AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return harvest == null ? NotFound() : View(harvest);
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(int? hiveId)
    {
        await LoadListsAsync(hiveId);
        return View(new HoneyHarvest { HiveId = hiveId ?? 0 });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("HiveId,HarvestDate,HoneyType,QuantityKg,MoisturePercent,PricePerKg,IsSold,Notes")] HoneyHarvest harvest)
    {
        await ValidateAsync(harvest);
        if (!ModelState.IsValid)
        {
            await LoadListsAsync(harvest.HiveId);
            return View(harvest);
        }
        _db.Add(harvest);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Добивът е добавен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var harvest = await _db.HoneyHarvests.FindAsync(id);
        if (harvest == null) return NotFound();
        await LoadListsAsync(harvest.HiveId);
        return View(harvest);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,HiveId,HarvestDate,HoneyType,QuantityKg,MoisturePercent,PricePerKg,IsSold,Notes")] HoneyHarvest harvest)
    {
        if (id != harvest.Id) return NotFound();
        if (!await _db.HoneyHarvests.AnyAsync(x => x.Id == id)) return NotFound();
        await ValidateAsync(harvest);
        if (!ModelState.IsValid)
        {
            await LoadListsAsync(harvest.HiveId);
            return View(harvest);
        }
        _db.Update(harvest);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Добивът е обновен.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var harvest = await _db.HoneyHarvests.Include(x => x.Hive).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return harvest == null ? NotFound() : View(harvest);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var harvest = await _db.HoneyHarvests.FindAsync(id);
        if (harvest == null) return NotFound();
        _db.HoneyHarvests.Remove(harvest);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Добивът е изтрит.";
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<HoneyHarvest> Filter(ListQuery query)
    {
        var harvests = _db.HoneyHarvests.Include(x => x.Hive).ThenInclude(h => h!.Apiary).AsNoTracking().AsQueryable();
        if (query.Search != null)
            harvests = harvests.Where(x => x.Hive!.Code.Contains(query.Search) || (x.Notes != null && x.Notes.Contains(query.Search)));
        if (int.TryParse(query.Filter, out var type))
            harvests = harvests.Where(x => (int)x.HoneyType == type);
        if (query.RefId.HasValue)
            harvests = harvests.Where(x => x.Hive!.ApiaryId == query.RefId);
        return harvests;
    }

    private async Task ValidateAsync(HoneyHarvest harvest)
    {
        if (harvest.HarvestDate.Date > DateTime.Today)
            ModelState.AddModelError(nameof(HoneyHarvest.HarvestDate), "Датата на добива не може да е в бъдещето.");
        if (harvest.HiveId > 0 && !await _db.Hives.AnyAsync(h => h.Id == harvest.HiveId))
            ModelState.AddModelError(nameof(HoneyHarvest.HiveId), "Избраният кошер не съществува.");
    }

    private async Task LoadListsAsync(int? hiveId) =>
        ViewBag.Hives = await SelectLists.HivesAsync(_db, hiveId, "-- изберете кошер --");

    private static string Csv(string s) => s.Contains(';') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
