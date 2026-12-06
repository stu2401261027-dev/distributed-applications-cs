using ApiaryManager.Web.Controllers;
using ApiaryManager.Web.Infrastructure;
using ApiaryManager.Web.Models;
using ApiaryManager.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Tests;

public class ApiariesControllerTests
{
    [Fact]
    public async Task Index_Guest_SeesFirstPageWithoutQueryRights()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new ApiariesController(db).WithUser(TestHelpers.Guest());

        var result = await controller.Index(new ListQuery { Search = "Родопа", Page = 2 });

        var model = Assert.IsType<ListViewModel<Apiary>>(Assert.IsType<ViewResult>(result).Model);
        Assert.False(model.CanQuery);
        Assert.False(model.CanEdit);
        Assert.Null(model.Query.Search);
        Assert.Equal(1, model.PageIndex);
        Assert.Equal(8, model.TotalCount); // търсенето е игнорирано
    }

    [Fact]
    public async Task Index_User_CanSearchAndFilter()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new ApiariesController(db).WithUser(TestHelpers.UserWithRole(Roles.User));

        var result = await controller.Index(new ListQuery { Search = "Пловдив", Filter = "organic" });

        var model = Assert.IsType<ListViewModel<Apiary>>(Assert.IsType<ViewResult>(result).Model);
        Assert.True(model.CanQuery);
        Assert.False(model.CanEdit);
        var only = Assert.Single(model.Items);
        Assert.Equal("Пчелин „Липите“", only.Name);
    }

    [Fact]
    public async Task Index_Admin_HasEditRights_AndSortsByArea()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new ApiariesController(db).WithUser(TestHelpers.UserWithRole(Roles.Admin));

        var result = await controller.Index(new ListQuery { SortBy = "area", Desc = true, PageSize = 5 });

        var model = Assert.IsType<ListViewModel<Apiary>>(Assert.IsType<ViewResult>(result).Model);
        Assert.True(model.CanEdit);
        Assert.Equal(5, model.Items.Count);
        Assert.Equal(2, model.TotalPages);
        Assert.Equal("Пчелин „Добруджа“", model.Items[0].Name);
    }

    [Fact]
    public async Task Create_Valid_SavesAndRedirects()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new ApiariesController(db).WithUser(TestHelpers.UserWithRole(Roles.Admin));

        var result = await controller.Create(new Apiary { Name = "Нов", Location = "Ямбол", EstablishedOn = DateTime.Today });

        Assert.IsType<RedirectToActionResult>(result);
        Assert.True(await db.Apiaries.AnyAsync(a => a.Name == "Нов"));
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsViewWithError()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new ApiariesController(db).WithUser(TestHelpers.UserWithRole(Roles.Admin));

        var result = await controller.Create(new Apiary { Name = "Пчелин „Липите“", Location = "x" });

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal(8, await db.Apiaries.CountAsync());
    }

    [Fact]
    public async Task Delete_ApiaryWithHives_IsRejected()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new ApiariesController(db).WithUser(TestHelpers.UserWithRole(Roles.Admin));
        var id = (await db.Apiaries.FirstAsync()).Id;

        var result = await controller.DeleteConfirmed(id);

        Assert.Equal("Delete", Assert.IsType<RedirectToActionResult>(result).ActionName);
        Assert.True(await db.Apiaries.AnyAsync(a => a.Id == id));
        Assert.NotNull(controller.TempData["Error"]);
    }

    [Fact]
    public async Task Delete_EmptyApiary_IsRemoved()
    {
        using var db = TestHelpers.CreateDb();
        var empty = new Apiary { Name = "Празен", Location = "x" };
        db.Apiaries.Add(empty);
        await db.SaveChangesAsync();
        var controller = new ApiariesController(db).WithUser(TestHelpers.UserWithRole(Roles.Admin));

        await controller.DeleteConfirmed(empty.Id);

        Assert.False(await db.Apiaries.AnyAsync(a => a.Id == empty.Id));
    }

    [Fact]
    public async Task Details_UnknownId_ReturnsNotFound()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new ApiariesController(db).WithUser(TestHelpers.Guest());
        Assert.IsType<NotFoundResult>(await controller.Details(9999));
    }
}

public class HivesControllerTests
{
    private sealed class FakePhotoService : IPhotoService
    {
        public string? Validate(IFormFile? file) => null;
        public Task<string> SaveAsync(IFormFile file) => Task.FromResult("/uploads/hives/fake.png");
        public void Delete(string? relativePath) { }
    }

    [Fact]
    public async Task Index_FilterByTypeAndApiary()
    {
        using var db = TestHelpers.CreateDb();
        var apiary = await db.Apiaries.FirstAsync(a => a.Name == "Пчелин „Липите“");
        var controller = new HivesController(db, new FakePhotoService()).WithUser(TestHelpers.UserWithRole(Roles.User));

        var result = await controller.Index(new ListQuery { Filter = ((int)HiveType.DadantBlatt).ToString(), RefId = apiary.Id, PageSize = 50 });

        var model = Assert.IsType<ListViewModel<Hive>>(Assert.IsType<ViewResult>(result).Model);
        Assert.NotEmpty(model.Items);
        Assert.All(model.Items, h =>
        {
            Assert.Equal(HiveType.DadantBlatt, h.HiveType);
            Assert.Equal(apiary.Id, h.ApiaryId);
        });
    }

    [Fact]
    public async Task Create_DuplicateCode_IsRejected()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new HivesController(db, new FakePhotoService()).WithUser(TestHelpers.UserWithRole(Roles.Admin));
        var apiaryId = (await db.Apiaries.FirstAsync()).Id;

        var result = await controller.Create(new Hive { Code = "K-001", ApiaryId = apiaryId }, null);

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(Hive.Code)));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesHiveWithInspectionsAndHarvests()
    {
        using var db = TestHelpers.CreateDb();
        var hive = await db.Hives.Include(h => h.Inspections).Include(h => h.Harvests)
            .FirstAsync(h => h.Inspections.Any() && h.Harvests.Any());
        var controller = new HivesController(db, new FakePhotoService()).WithUser(TestHelpers.UserWithRole(Roles.Admin));

        await controller.DeleteConfirmed(hive.Id);

        Assert.False(await db.Hives.AnyAsync(h => h.Id == hive.Id));
        Assert.False(await db.Inspections.AnyAsync(i => i.HiveId == hive.Id));
        Assert.False(await db.HoneyHarvests.AnyAsync(x => x.HiveId == hive.Id));
    }
}

public class InspectionsAndHarvestsControllerTests
{
    [Fact]
    public async Task Inspection_InFuture_IsRejected()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new InspectionsController(db).WithUser(TestHelpers.UserWithRole(Roles.Admin));
        var hiveId = (await db.Hives.FirstAsync()).Id;

        var result = await controller.Create(new Inspection { HiveId = hiveId, Inspector = "X", InspectionDate = DateTime.Today.AddDays(3) });

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(Inspection.InspectionDate)));
    }

    [Fact]
    public async Task Inspections_FilterDisease_ReturnsOnlyDiseased()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new InspectionsController(db).WithUser(TestHelpers.UserWithRole(Roles.User));

        var result = await controller.Index(new ListQuery { Filter = "disease", PageSize = 50 });

        var model = Assert.IsType<ListViewModel<Inspection>>(Assert.IsType<ViewResult>(result).Model);
        Assert.NotEmpty(model.Items);
        Assert.All(model.Items, i => Assert.False(string.IsNullOrEmpty(i.DiseaseDetected)));
    }

    [Fact]
    public async Task Harvest_Edit_UpdatesQuantity()
    {
        using var db = TestHelpers.CreateDb();
        var harvest = await db.HoneyHarvests.AsNoTracking().FirstAsync();
        db.ChangeTracker.Clear();
        var controller = new HarvestsController(db).WithUser(TestHelpers.UserWithRole(Roles.Admin));
        harvest.QuantityKg = 33.3;

        var result = await controller.Edit(harvest.Id, harvest);

        Assert.IsType<RedirectToActionResult>(result);
        db.ChangeTracker.Clear();
        Assert.Equal(33.3, (await db.HoneyHarvests.FindAsync(harvest.Id))!.QuantityKg);
    }

    [Fact]
    public async Task Harvest_ExportCsv_ReturnsCsvFile()
    {
        using var db = TestHelpers.CreateDb();
        var controller = new HarvestsController(db).WithUser(TestHelpers.UserWithRole(Roles.User));

        var result = await controller.ExportCsv(new ListQuery { Filter = ((int)HoneyType.Acacia).ToString() });

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("text/csv", file.ContentType);
        var text = System.Text.Encoding.UTF8.GetString(file.FileContents);
        Assert.Contains("Акациев", text);
        Assert.DoesNotContain("Липов", text);
    }
}
