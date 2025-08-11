using CashedRepositorySample.Application.Abstractions.Data;
using CashedRepositorySample.Application.Dtos;
using CashedRepositorySample.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CashedRepositorySample.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BooksController : ControllerBase
    {
        #region Constructor

        private readonly IRepository<Books> _repo;
        private readonly IUnitOfWork _uow;

        public BooksController(IRepository<Books> repo, IUnitOfWork uow)
        {
            _repo = repo;
            _uow = uow;
        }

        #endregion


        #region Get
        
        
        // GET: api/books?page=1&pageSize=20
        [HttpGet]
        public async Task<ActionResult<PagedResult<Books>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _repo.PageAsync(page, pageSize, orderBy: q => q.OrderByDescending(b => b.CreatedAt), cancellationToken: ct);
            return Ok(result);
        }

        // GET: api/books/{id}
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<Books>> GetById(Guid id, CancellationToken ct)
        {
            var entity = await _repo.GetByIdAsync(ct, id);
            if (entity is null) return NotFound();
            return Ok(entity);
        }


        #endregion

        #region Post

        // POST: api/books
        [HttpPost]
        public async Task<ActionResult<Books>> Create([FromBody] BookCreateDto request, CancellationToken ct)
        {
            var entity = new Books
            {
                Id = Guid.NewGuid(),
                BookName = request.BookName,
                PageCount = request.PageCount,
                // CreatedAt is set in DbContext.SaveChangesAsync
            };

            await _repo.AddAsync(entity, ct);
            await _uow.SaveChangesAsync(ct);

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
        }

        #endregion

        #region Put

        // PUT: api/books/{id}
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] BookUpdateDto request, CancellationToken ct)
        {
            var entity = await _repo.GetByIdAsync(ct, id);
            if (entity is null) return NotFound();

            entity.BookName = request.BookName;
            entity.PageCount = request.PageCount;
           

            _repo.Update(entity);
            await _uow.SaveChangesAsync(ct);
            return NoContent();
        }


        #endregion

        #region Delete

        // DELETE: api/books/{id}
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var entity = await _repo.GetByIdAsync(ct, id);
            if (entity is null) return NotFound();

            _repo.Remove(entity); // Will be soft-deleted if your DbContext overrides deletion
            await _uow.SaveChangesAsync(ct);
            return NoContent();
        }

        #endregion
    }
}
