using System.ComponentModel.DataAnnotations;
using BookStore.Web.Gravity.Data;
using BookStore.Web.Gravity.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Web.Areas.Gravity.Controllers.Api;

[ApiController]
[Route("api/gravity/publishers")]
[Authorize]
[Produces("application/json")]
public class PublishersApiController : ControllerBase
{
    private readonly GravityContext _db;

    public PublishersApiController(GravityContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PublisherOptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IEnumerable<PublisherOptionDto>>> Search(
        [FromQuery, Required, MinLength(2), MaxLength(100)] string name,
        [FromQuery, Range(1, 50)] int limit = 20,
        CancellationToken ct = default)
    {
        var escaped = name.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var pattern = $"%{escaped}%";

        var items = await _db.Publishers
            .AsNoTracking()
            .Where(p => p.PublisherName != null && EF.Functions.Like(p.PublisherName, pattern, "\\"))
            .OrderBy(p => p.PublisherName)
            .Take(limit)
            .Select(p => new PublisherOptionDto(p.PublisherId, p.PublisherName!))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PublisherDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublisherDetailsDto>> GetById(int id, CancellationToken ct = default)
    {
        var publisher = await _db.Publishers
            .AsNoTracking()
            .Where(p => p.PublisherId == id)
            .Select(p => new PublisherDetailsDto(p.PublisherId, p.PublisherName ?? "", p.Books.Count))
            .FirstOrDefaultAsync(ct);

        return publisher is null ? NotFound() : Ok(publisher);
    }

    [HttpPost]
    [Authorize(Policy = "GravityWrite")]
    [ProducesResponseType(typeof(PublisherOptionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PublisherOptionDto>> Create([FromBody] CreatePublisherDto dto, CancellationToken ct = default)
    {
        var name = dto.Name.Trim();
        var exists = await _db.Publishers.AnyAsync(
            p => p.PublisherName != null && p.PublisherName.ToLower() == name.ToLower(), ct);

        if (exists) return Conflict(new { message = "Wydawca o tej nazwie już istnieje." });

        var nextId = (await _db.Publishers.MaxAsync(p => (int?)p.PublisherId, ct) ?? 0) + 1;
        var entity = new Publisher { PublisherId = nextId, PublisherName = name };
        _db.Publishers.Add(entity);
        await _db.SaveChangesAsync(ct);

        var result = new PublisherOptionDto(entity.PublisherId, entity.PublisherName!);
        return CreatedAtAction(nameof(GetById), new { id = entity.PublisherId }, result);
    }
}

public record PublisherOptionDto(int Id, string Name);

public record PublisherDetailsDto(int Id, string Name, int BookCount);

public record CreatePublisherDto([Required, MinLength(2), MaxLength(100)] string Name);
