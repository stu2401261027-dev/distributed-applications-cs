using System.Linq.Expressions;
using System.Security.Claims;

namespace ApiaryManager.Web.Infrastructure;

/// <summary>
/// Параметрите на списъчните изгледи: търсене (два критерия), сортиране и странициране.
/// </summary>
public class ListQuery
{
    public static readonly int[] AllowedPageSizes = { 5, 10, 20, 50 };
    public const int DefaultPageSize = 10;

    /// <summary>Критерий 1 – свободен текст.</summary>
    public string? Search { get; set; }

    /// <summary>Критерий 2 – филтър (жанр, статус, роля и т.н.).</summary>
    public string? Filter { get; set; }

    /// <summary>Критерий 3 (по избор) – например автор.</summary>
    public int? RefId { get; set; }

    public string? SortBy { get; set; }
    public bool Desc { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>
    /// Ниво 0 (гост) няма право на търсене, сортиране и странициране – вижда само първата страница
    /// с подредбата по подразбиране. Ниво 1 и 2 получават заявката такава, каквато е.
    /// </summary>
    public ListQuery ForUser(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
            return new ListQuery();

        return new ListQuery
        {
            Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim(),
            Filter = string.IsNullOrWhiteSpace(Filter) ? null : Filter.Trim(),
            RefId = RefId,
            SortBy = SortBy,
            Desc = Desc,
            Page = Page < 1 ? 1 : Page,
            PageSize = AllowedPageSizes.Contains(PageSize) ? PageSize : DefaultPageSize
        };
    }

    public object ToRouteValues(string? sortBy = null, bool? desc = null, int? page = null) => new
    {
        Search,
        Filter,
        RefId,
        SortBy = sortBy ?? SortBy,
        Desc = desc ?? Desc,
        Page = page ?? Page,
        PageSize
    };
}

public static class QueryableExtensions
{
    /// <summary>Сортира по ключ от речник с позволени колони (защита от произволни изрази).</summary>
    public static IQueryable<T> ApplySort<T>(
        this IQueryable<T> source,
        ListQuery query,
        IReadOnlyDictionary<string, Expression<Func<T, object?>>> columns,
        string defaultKey)
    {
        var key = query.SortBy != null && columns.ContainsKey(query.SortBy) ? query.SortBy : defaultKey;
        query.SortBy = key;
        var expr = columns[key];
        return query.Desc ? source.OrderByDescending(expr) : source.OrderBy(expr);
    }
}
