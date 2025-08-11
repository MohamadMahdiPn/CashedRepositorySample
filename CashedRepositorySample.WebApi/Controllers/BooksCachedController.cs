using CashedRepositorySample.Application.Abstractions.Data;
using CashedRepositorySample.Application.Dtos;
using CashedRepositorySample.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace CashedRepositorySample.WebApi.Controllers
{
    /// <summary>
    /// Uses IRepository<Book> which is decorated with Redis caching.
    /// First read -> DB + save to Redis. Subsequent reads -> Redis (until invalidated).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public sealed class BooksCachedController : ControllerBase
    {
        private readonly IRepository<Books> _repo; // decorated with cache
        private readonly IUnitOfWork _uow;

        public BooksCachedController(IRepository<Books> repo, IUnitOfWork uow)
        {
            _repo = repo;
            _uow = uow;
        }

        // GET: api/bookscached?page=1&pageSize=20
        // Populates/reads a cached paged result
        [HttpGet]
        public async Task<ActionResult<PagedResult<Books>>> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            var result = await _repo.PageAsync(
                page: page,
                pageSize: pageSize,
                predicate: null,
                orderBy: q => q.OrderByDescending(b => b.CreatedAt),
                cancellationToken: ct);

            return Ok(result);
        }

        // GET: api/bookscached/{id}
        // Populates/reads a cached single item by Id (single-key PK expected)
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<Books>> GetById(Guid id, CancellationToken ct)
        {
            var entity = await _repo.GetByIdAsync(ct, id);
            if (entity is null) return NotFound();
            return Ok(entity);
        }

        // POST: api/bookscached
        // Creates and (with proper invalidation wiring) bumps cache version for Book
        [HttpPost]
        public async Task<ActionResult<Books>> Create([FromBody] BookCreateDto request, CancellationToken ct)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var entity = new Books
            {
                Id = Guid.NewGuid(),
                BookName = request.BookName,
                PageCount = request.PageCount,
            };

            await _repo.AddAsync(entity, ct);
            await _uow.SaveChangesAsync(ct); // triggers invalidation if you bump version on SaveChanges

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
        }

        // PUT: api/bookscached/{id}
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] BookUpdateDto request, CancellationToken ct)
        {
            var entity = await _repo.GetByIdAsync(ct, id);
            if (entity is null) return NotFound();

            entity.BookName = request.BookName;
            entity.PageCount = request.PageCount;

            _repo.Update(entity);
            await _uow.SaveChangesAsync(ct); // invalidates cached pages/items (via version bump)
            return NoContent();
        }

        // DELETE: api/bookscached/{id}
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var entity = await _repo.GetByIdAsync(ct, id);
            if (entity is null) return NotFound();

            _repo.Remove(entity);
            await _uow.SaveChangesAsync(ct); // invalidates cache
            return NoContent();
        }

        [HttpGet("ping")]
        public async Task<IActionResult> Ping([FromServices] IDistributedCache cache, CancellationToken ct)
        {
            var key = "debug:ping";
            await cache.SetStringAsync(key, DateTime.UtcNow.ToString("O"),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) }, ct);

            var val = await cache.GetStringAsync(key, ct);
            return Ok(new { key, val });
        }
    }

}
