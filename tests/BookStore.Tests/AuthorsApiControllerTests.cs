using BookStore.Web.Areas.Gravity.Controllers.Api;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Tests;

public class AuthorsApiControllerTests : IDisposable
{
    private readonly GravityTestDb _db = new();

    private async Task<List<AuthorOptionDto>> Search(string name, int limit = 20)
    {
        using var ctx = _db.CreateContext();
        var result = await new AuthorsApiController(ctx).Search(name, limit);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        return Assert.IsAssignableFrom<IEnumerable<AuthorOptionDto>>(ok.Value).ToList();
    }

    [Fact]
    public async Task Search_ReturnsMatchingAuthors_IgnoringCase_Sorted()
    {
        var list = await Search("in");
        Assert.Equal(new[] { "J.K. Rowling", "Stephen King" }, list.Select(a => a.Name));
    }

    [Theory]
    [InlineData("king", 1)]
    [InlineData("in", 2)]
    [InlineData("xyz", 0)]
    public async Task Search_ReturnsExpectedCount(string name, int expected) =>
        Assert.Equal(expected, (await Search(name)).Count);

    [Fact]
    public async Task Search_RespectsLimit() =>
        Assert.Single(await Search("in", limit: 1));

    [Fact]
    public async Task Search_SkipsAuthorsWithoutName()
    {
        var list = await Search("a");
        Assert.DoesNotContain(list, a => a.Id == 4 || a.Name is null);
    }

    public void Dispose() => _db.Dispose();
}