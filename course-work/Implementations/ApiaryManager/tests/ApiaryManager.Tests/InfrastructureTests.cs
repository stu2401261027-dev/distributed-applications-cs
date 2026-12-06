using ApiaryManager.Web.Infrastructure;
using ApiaryManager.Web.Models;

namespace ApiaryManager.Tests;

public class PaginatedListTests
{
    [Fact]
    public async Task CreateAsync_ReturnsRequestedPage()
    {
        using var db = TestHelpers.CreateDb();
        var page = await PaginatedList<Hive>.CreateAsync(db.Hives.OrderBy(h => h.Code), 2, 10);

        Assert.Equal(36, page.TotalCount);
        Assert.Equal(4, page.TotalPages);
        Assert.Equal(10, page.Count);
        Assert.Equal("K-011", page[0].Code);
        Assert.True(page.HasPreviousPage);
        Assert.True(page.HasNextPage);
        Assert.Equal(11, page.FirstItemNumber);
        Assert.Equal(20, page.LastItemNumber);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(99, 4)]
    public async Task CreateAsync_ClampsPageIntoValidRange(int requested, int expected)
    {
        using var db = TestHelpers.CreateDb();
        var page = await PaginatedList<Hive>.CreateAsync(db.Hives.OrderBy(h => h.Code), requested, 10);
        Assert.Equal(expected, page.PageIndex);
        Assert.NotEmpty(page);
    }

    [Fact]
    public async Task CreateAsync_EmptySource_HasOnePageAndNoItems()
    {
        using var db = TestHelpers.CreateDb(seed: false);
        var page = await PaginatedList<Hive>.CreateAsync(db.Hives, 1, 10);
        Assert.Empty(page);
        Assert.Equal(1, page.TotalPages);
        Assert.Equal(0, page.FirstItemNumber);
    }
}

public class ListQueryTests
{
    [Fact]
    public void ForUser_Guest_IgnoresSearchSortAndPaging()
    {
        var q = new ListQuery { Search = "K-1", Filter = "2", RefId = 3, SortBy = "frames", Desc = true, Page = 3, PageSize = 50 };
        var result = q.ForUser(TestHelpers.Guest());

        Assert.Null(result.Search);
        Assert.Null(result.Filter);
        Assert.Null(result.RefId);
        Assert.Null(result.SortBy);
        Assert.False(result.Desc);
        Assert.Equal(1, result.Page);
        Assert.Equal(ListQuery.DefaultPageSize, result.PageSize);
    }

    [Fact]
    public void ForUser_RegisteredUser_KeepsQueryAndTrimsSearch()
    {
        var q = new ListQuery { Search = "  Карника ", SortBy = "frames", Desc = true, Page = 2, PageSize = 20 };
        var result = q.ForUser(TestHelpers.UserWithRole(TestHelpers.User));

        Assert.Equal("Карника", result.Search);
        Assert.Equal("frames", result.SortBy);
        Assert.True(result.Desc);
        Assert.Equal(2, result.Page);
        Assert.Equal(20, result.PageSize);
    }

    [Theory]
    [InlineData(7, ListQuery.DefaultPageSize)]
    [InlineData(1000, ListQuery.DefaultPageSize)]
    [InlineData(50, 50)]
    public void ForUser_OnlyAllowsWhitelistedPageSizes(int requested, int expected)
    {
        var result = new ListQuery { PageSize = requested }.ForUser(TestHelpers.UserWithRole(TestHelpers.User));
        Assert.Equal(expected, result.PageSize);
    }

    [Fact]
    public void ApplySort_UnknownColumn_FallsBackToDefault()
    {
        using var db = TestHelpers.CreateDb();
        var query = new ListQuery { SortBy = "DROP TABLE" };
        var first = db.Hives.ApplySort(query, Web.Controllers.HivesController.SortColumns, "code").First();
        Assert.Equal("K-001", first.Code);
        Assert.Equal("code", query.SortBy);
    }

    [Fact]
    public void ApplySort_Descending_ReversesOrder()
    {
        using var db = TestHelpers.CreateDb();
        var query = new ListQuery { SortBy = "frames", Desc = true };
        var frames = db.Hives.ApplySort(query, Web.Controllers.HivesController.SortColumns, "code").Select(h => h.FramesCount).ToList();
        Assert.Equal(frames.OrderByDescending(f => f), frames);
    }
}

public class EnumExtensionsTests
{
    [Fact]
    public void DisplayName_ReturnsBulgarianName()
    {
        Assert.Equal("Акациев", HoneyType.Acacia.DisplayName());
        Assert.Equal("Дадан-Блат", HiveType.DadantBlatt.DisplayName());
    }
}
