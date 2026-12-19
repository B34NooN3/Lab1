using System.ComponentModel.DataAnnotations;
using BookStore.Web.Gravity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Web.Areas.Gravity.Controllers.Api;

[ApiController]
[Route("api/gravity/authors")]
[Authorize]
[Produces("application/json")]
public class AuthorsApiController : ControllerBase
{
    private readonly GravityContext _db;

    public AuthorsApiController(GravityContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AuthorOptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<AuthorOptionDto>>> Search(
        [FromQuery, Required, MinLength(2), MaxLength(100)] string name,
        [FromQuery, Range(1, 50)] int limit = 20,
        CancellationToken ct = default)
    {
        var escaped = name.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var pattern = $"%{escaped}%";

        var items = await _db.Authors
            .AsNoTracking()
            .Where(a => a.AuthorName != null && EF.Functions.Like(a.AuthorName, pattern, "\\"))
            .OrderBy(a => a.AuthorName)
            .Take(limit)
            .Select(a => new AuthorOptionDto(a.AuthorId, a.AuthorName!))
            .ToListAsync(ct);

        return Ok(items);
    }
}

public record AuthorOptionDto(int Id, string Name);