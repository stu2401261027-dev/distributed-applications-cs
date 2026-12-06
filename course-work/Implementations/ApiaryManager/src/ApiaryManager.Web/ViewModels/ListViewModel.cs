using ApiaryManager.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ApiaryManager.Web.ViewModels;

/// <summary>Негенеричната част от модела на списък – използва се от общите partial изгледи.</summary>
public interface IListViewModel
{
    ListQuery Query { get; }
    bool CanQuery { get; }
    bool CanEdit { get; }
    int PageIndex { get; }
    int TotalPages { get; }
    int TotalCount { get; }
    int FirstItemNumber { get; }
    int LastItemNumber { get; }
    IEnumerable<SelectListItem> FilterOptions { get; }
    IEnumerable<SelectListItem> RefOptions { get; }
}

/// <summary>Общ модел за всички Read (Index) изгледи.</summary>
public class ListViewModel<T> : IListViewModel
{
    public required PaginatedList<T> Items { get; init; }
    public required ListQuery Query { get; init; }

    /// <summary>Дали текущият потребител може да търси/сортира/странира (ниво 1+).</summary>
    public bool CanQuery { get; init; }

    /// <summary>Дали текущият потребител може да създава/редактира/трие (ниво 2).</summary>
    public bool CanEdit { get; init; }

    public IEnumerable<SelectListItem> FilterOptions { get; init; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> RefOptions { get; init; } = Enumerable.Empty<SelectListItem>();

    public int PageIndex => Items.PageIndex;
    public int TotalPages => Items.TotalPages;
    public int TotalCount => Items.TotalCount;
    public int FirstItemNumber => Items.FirstItemNumber;
    public int LastItemNumber => Items.LastItemNumber;
}
