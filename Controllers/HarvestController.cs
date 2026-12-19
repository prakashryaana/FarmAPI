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
    public class HarvestController : ControllerBase
    {
        private readonly HarvestService _harvestService;

        public HarvestController(HarvestService harvestService)
        {
            _harvestService = harvestService;
        }

        [HttpGet]
        public async Task<ActionResult<List<Harvest>>> Get() =>
            await _harvestService.GetAsync();

        [HttpGet("{harvestId}")]
        public async Task<ActionResult<Harvest>> GetByHarvestId(string harvestId)
        {
            var harvest = await _harvestService.GetByHarvestIdAsync(harvestId);

            if (harvest is null)
            {
                return NotFound();
            }

            return harvest;
        }

        [HttpGet("farm/{farmId}")]
        public async Task<ActionResult<List<Harvest>>> GetByFarmId(string farmId)
        {
            var harvests = await _harvestService.GetByFarmIdAsync(farmId);
            return harvests;
        }

        [HttpGet("crop/{cropId}")]
        public async Task<ActionResult<List<Harvest>>> GetByCropId(string cropId)
        {
            var harvests = await _harvestService.GetByCropIdAsync(cropId);
            return harvests;
        }

        [HttpGet("farm/{farmId}/crop/{cropId}")]
        public async Task<ActionResult<List<Harvest>>> GetByFarmIdAndCropId(string farmId, string cropId)
        {
            var harvests = await _harvestService.GetByFarmIdAndCropIdAsync(farmId, cropId);
            return harvests;
        }

        [HttpGet("date-range")]
        public async Task<ActionResult<List<Harvest>>> GetByHarvestDateRange(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            {
                return BadRequest("startDate cannot be greater than endDate.");
            }

            var harvests = await _harvestService.GetByHarvestDateRangeAsync(startDate, endDate);
            return harvests;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateHarvestDto newHarvestDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var harvestId = string.IsNullOrWhiteSpace(newHarvestDto.HarvestId)
                ? Guid.NewGuid().ToString()
                : newHarvestDto.HarvestId;

            var existingHarvest = await _harvestService.GetByHarvestIdAsync(harvestId);
            if (existingHarvest != null)
            {
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = $"A harvest record with HarvestId '{harvestId}' already exists.",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = HttpContext.Request.Path
                };
                return BadRequest(problem);
            }

            var newHarvest = new Harvest
            {
                HarvestId = harvestId,
                FarmId = newHarvestDto.FarmId,
                CropId = newHarvestDto.CropId,
                SowingDate = newHarvestDto.SowingDate,
                Yield = newHarvestDto.Yield,
                NumberOfBags = newHarvestDto.NumberOfBags,
                HarvestDate = newHarvestDto.HarvestDate,
                EstimatedHarvestDate = newHarvestDto.EstimatedHarvestDate,
                EstimatedYield = newHarvestDto.EstimatedYield,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            try
            {
                await _harvestService.CreateAsync(newHarvest);
            }
            catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = $"A harvest record with HarvestId '{harvestId}' already exists.",
                    Status = StatusCodes.Status409Conflict,
                    Instance = HttpContext.Request.Path
                };
                return Conflict(problem);
            }

            return CreatedAtAction(nameof(GetByHarvestId), new { harvestId = newHarvest.HarvestId }, newHarvest);
        }

        [HttpPut("{harvestId}")]
        public async Task<IActionResult> Update(string harvestId, [FromBody] UpdateHarvestDto updatedHarvestDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existingHarvest = await _harvestService.GetByHarvestIdAsync(harvestId);
            if (existingHarvest == null)
            {
                return NotFound();
            }

            if (updatedHarvestDto.FarmId != null) existingHarvest.FarmId = updatedHarvestDto.FarmId;
            if (updatedHarvestDto.CropId != null) existingHarvest.CropId = updatedHarvestDto.CropId;
            if (updatedHarvestDto.SowingDate.HasValue) existingHarvest.SowingDate = updatedHarvestDto.SowingDate.Value;
            if (updatedHarvestDto.Yield.HasValue) existingHarvest.Yield = updatedHarvestDto.Yield;
            if (updatedHarvestDto.NumberOfBags.HasValue) existingHarvest.NumberOfBags = updatedHarvestDto.NumberOfBags;
            if (updatedHarvestDto.HarvestDate.HasValue) existingHarvest.HarvestDate = updatedHarvestDto.HarvestDate;
            if (updatedHarvestDto.EstimatedHarvestDate.HasValue) existingHarvest.EstimatedHarvestDate = updatedHarvestDto.EstimatedHarvestDate;
            if (updatedHarvestDto.EstimatedYield.HasValue) existingHarvest.EstimatedYield = updatedHarvestDto.EstimatedYield;

            await _harvestService.UpdateAsync(harvestId, existingHarvest);
            return NoContent();
        }

        [HttpDelete("{harvestId}")]
        public async Task<IActionResult> Delete(string harvestId)
        {
            var existingHarvest = await _harvestService.GetByHarvestIdAsync(harvestId);

            if (existingHarvest is null)
            {
                return NotFound();
            }

            await _harvestService.RemoveAsync(harvestId);
            return NoContent();
        }
    }
}
