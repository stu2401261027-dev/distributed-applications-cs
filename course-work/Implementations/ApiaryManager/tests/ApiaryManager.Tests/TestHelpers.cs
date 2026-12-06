using System.Security.Claims;
using ApiaryManager.Web.Data;
using ApiaryManager.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Tests;

internal static class TestHelpers
{
    public static ApiaryDbContext CreateDb(bool seed = true)
    {
        var options = new DbContextOptionsBuilder<ApiaryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApiaryDbContext(options);
        if (seed) DbSeeder.SeedSampleDataAsync(db).GetAwaiter().GetResult();
        return db;
    }

    public static ClaimsPrincipal Guest() => new(new ClaimsIdentity());

    public static ClaimsPrincipal UserWithRole(string? role)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, "test@apiary.bg"), new(ClaimTypes.NameIdentifier, "test-id") };
        if (role != null) claims.Add(new Claim(ClaimTypes.Role, role));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    public static T WithUser<T>(this T controller, ClaimsPrincipal user) where T : Controller
    {
        var http = new DefaultHttpContext { User = user };
        controller.ControllerContext = new ControllerContext { HttpContext = http };
        controller.TempData = new TempDataDictionary(http, new FakeTempDataProvider());
        return controller;
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    public static string Admin => Roles.Admin;
    public static string User => Roles.User;
}
