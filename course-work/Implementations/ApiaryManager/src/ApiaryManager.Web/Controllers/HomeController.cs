using System.Diagnostics;
using ApiaryManager.Web.Data;
using ApiaryManager.Web.Infrastructure;
using ApiaryManager.Web.Models;
using ApiaryManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApiaryDbContext _db;

    public HomeController(ApiaryDbContext db) => _db = db;

    /// <summary>Табло със статистики.</summary>
    public async Task<IActionResult> Index()
    {
        var yearStart = new DateTime(DateTime.Today.Year, 1, 1);
        var monthAgo = DateTime.Today.AddDays(-30);

        var harvests = await _db.HoneyHarvests.AsNoTracking()
            .Select(x => new { x.HarvestDate, x.HoneyType, x.QuantityKg, x.PricePerKg, x.IsSold })
            .ToListAsync();

        var model = new DashboardViewModel
        {
            ApiariesCount = await _db.Apiaries.CountAsync(),
            ActiveHivesCount = await _db.Hives.CountAsync(h => h.IsActive),
            InactiveHivesCount = await _db.Hives.CountAsync(h => !h.IsActive),
            InspectionsLast30Days = await _db.Inspections.CountAsync(i => i.InspectionDate >= monthAgo),
            DiseaseAlertsLast30Days = await _db.Inspections.CountAsync(i => i.InspectionDate >= monthAgo && i.DiseaseDetected != null && i.DiseaseDetected != ""),
            HoneyKgThisYear = Math.Round(harvests.Where(x => x.HarvestDate >= yearStart).Sum(x => x.QuantityKg), 1),
            HoneyKgTotal = Math.Round(harvests.Sum(x => x.QuantityKg), 1),
            SoldValueTotal = harvests.Where(x => x.IsSold).Sum(x => Math.Round((decimal)x.QuantityKg * x.PricePerKg, 2)),
            KgByHoneyType = harvests.GroupBy(x => x.HoneyType)
                .OrderByDescending(g => g.Sum(x => x.QuantityKg))
                .Select(g => (g.Key.DisplayName(), Math.Round(g.Sum(x => x.QuantityKg), 1)))
                .ToList(),
            RecentInspections = await _db.Inspections.Include(i => i.Hive).AsNoTracking()
                .OrderByDescending(i => i.InspectionDate).Take(5).ToListAsync()
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
