using System.ComponentModel.DataAnnotations;
using System.Reflection;
using ApiaryManager.Web.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Infrastructure;

public static class EnumExtensions
{
    /// <summary>Връща [Display(Name)] на стойност от enum (на български).</summary>
    public static string DisplayName(this Enum value) =>
        value.GetType().GetMember(value.ToString()).FirstOrDefault()?
            .GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
}

/// <summary>Падащи менюта, използвани в изгледите.</summary>
public static class SelectLists
{
    public static IEnumerable<SelectListItem> Enum<TEnum>(string? selected, string? allLabel = null) where TEnum : struct, Enum
    {
        var items = System.Enum.GetValues<TEnum>()
            .Select(v => new SelectListItem(v.DisplayName(), Convert.ToInt32(v).ToString(), Convert.ToInt32(v).ToString() == selected))
            .ToList();
        if (allLabel != null) items.Insert(0, new SelectListItem(allLabel, ""));
        return items;
    }

    public static async Task<List<SelectListItem>> ApiariesAsync(ApiaryDbContext db, int? selected = null, string? allLabel = null)
    {
        var items = await db.Apiaries.OrderBy(a => a.Name)
            .Select(a => new SelectListItem(a.Name, a.Id.ToString(), a.Id == selected)).ToListAsync();
        if (allLabel != null) items.Insert(0, new SelectListItem(allLabel, ""));
        return items;
    }

    public static async Task<List<SelectListItem>> HivesAsync(ApiaryDbContext db, int? selected = null, string? allLabel = null)
    {
        var items = await db.Hives.OrderBy(h => h.Code)
            .Select(h => new SelectListItem(h.Code + " (" + h.Apiary!.Name + ")", h.Id.ToString(), h.Id == selected)).ToListAsync();
        if (allLabel != null) items.Insert(0, new SelectListItem(allLabel, ""));
        return items;
    }
}
