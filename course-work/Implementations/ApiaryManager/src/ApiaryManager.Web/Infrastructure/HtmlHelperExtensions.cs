using System.Text.Encodings.Web;
using ApiaryManager.Web.ViewModels;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ApiaryManager.Web.Infrastructure;

public static class HtmlHelperExtensions
{
    /// <summary>
    /// Заглавие на колона. За потребители от ниво 1+ е линк за сортиране (с индикатор ▲/▼),
    /// за гости – обикновен текст.
    /// </summary>
    public static IHtmlContent SortHeader(this IHtmlHelper html, IListViewModel model, string text, string key)
    {
        var encoded = HtmlEncoder.Default.Encode(text);
        if (!model.CanQuery)
            return new HtmlString(encoded);

        var q = model.Query;
        var isCurrent = q.SortBy == key;
        var desc = isCurrent && !q.Desc;
        var urlHelper = html.ViewContext.HttpContext.RequestServices
            .GetRequiredService<IUrlHelperFactory>().GetUrlHelper(html.ViewContext);
        var url = urlHelper.Action(null, q.ToRouteValues(sortBy: key, desc: desc, page: 1));
        var arrow = isCurrent ? (q.Desc ? " ▼" : " ▲") : "";
        var css = isCurrent ? "sort-link active" : "sort-link";
        return new HtmlString($"<a class=\"{css}\" href=\"{HtmlEncoder.Default.Encode(url ?? "#")}\">{encoded}{arrow}</a>");
    }

    public static string YesNo(this bool value) => value ? "Да" : "Не";
}
