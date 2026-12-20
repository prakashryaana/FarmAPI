using FarmAPI.Models;
using FarmAPI.Models.Dtos;
using FarmAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace FarmAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FactoryController : ControllerBase
    {
        private readonly FactoryService _factoryService;

        public FactoryController(FactoryService factoryService)
        {
            _factoryService = factoryService;
        }

        [HttpGet]
        public async Task<ActionResult<List<Factory>>> Get() =>
            await _factoryService.GetAsync();

        [HttpGet("{factoryId}")]
        public async Task<ActionResult<Factory>> GetByFactoryId(string factoryId)
        {
            var factory = await _factoryService.GetByFactoryIdAsync(factoryId);

            if (factory is null)
            {
                return NotFound();
            }

            return factory;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateFactoryDto newFactoryDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var factoryId = string.IsNullOrWhiteSpace(newFactoryDto.FactoryId)
                ? Guid.NewGuid().ToString()
                : newFactoryDto.FactoryId;

            var existingFactory = await _factoryService.GetByFactoryIdAsync(factoryId);
            if (existingFactory != null)
            {
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = $"A factory with FactoryId '{factoryId}' already exists.",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = HttpContext.Request.Path
                };
                return BadRequest(problem);
            }

            var newFactory = new Factory
            {
                FactoryId = factoryId,
                Name = newFactoryDto.Name,
                Location = newFactoryDto.Location,
                GeoLocation = newFactoryDto.GeoLocation,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            try
            {
                await _factoryService.CreateAsync(newFactory);
            }
            catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = $"A factory with FactoryId '{factoryId}' already exists.",
                    Status = StatusCodes.Status409Conflict,
                    Instance = HttpContext.Request.Path
                };
                return Conflict(problem);
            }

            return CreatedAtAction(nameof(GetByFactoryId), new { factoryId = newFactory.FactoryId }, newFactory);
        }

        [HttpPut("{factoryId}")]
        public async Task<IActionResult> Update(string factoryId, [FromBody] UpdateFactoryDto updatedFactoryDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existingFactory = await _factoryService.GetByFactoryIdAsync(factoryId);
            if (existingFactory == null)
            {
                return NotFound();
            }

            if (updatedFactoryDto.Name != null) existingFactory.Name = updatedFactoryDto.Name;
            if (updatedFactoryDto.Location != null) existingFactory.Location = updatedFactoryDto.Location;
            if (updatedFactoryDto.GeoLocation != null) existingFactory.GeoLocation = updatedFactoryDto.GeoLocation;

            await _factoryService.UpdateAsync(factoryId, existingFactory);
            return NoContent();
        }

        [HttpDelete("{factoryId}")]
        public async Task<IActionResult> Delete(string factoryId)
        {
            var existingFactory = await _factoryService.GetByFactoryIdAsync(factoryId);

            if (existingFactory is null)
            {
                return NotFound();
            }

            await _factoryService.RemoveAsync(factoryId);
            return NoContent();
        }
    }
}
