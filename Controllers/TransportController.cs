using FarmAPI.Models;
using FarmAPI.Models.Dtos;
using FarmAPI.Services;
using FarmAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace FarmAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TransportController : ControllerBase
    {
        private readonly TransportService _transportService;
        private readonly HarvestService _harvestService;
        private readonly FactoryService _factoryService;

        public TransportController(
            TransportService transportService,
            HarvestService harvestService,
            FactoryService factoryService)
        {
            _transportService = transportService;
            _harvestService = harvestService;
            _factoryService = factoryService;
        }

        [HttpGet]
        public async Task<ActionResult<List<Transport>>> Get() =>
            await _transportService.GetAsync();

        [HttpGet("{transportId}")]
        public async Task<ActionResult<Transport>> GetByTransportId(string transportId)
        {
            var transport = await _transportService.GetByTransportIdAsync(transportId);

            if (transport is null)
            {
                return NotFound();
            }

            return transport;
        }

        [HttpGet("harvest/{harvestId}")]
        public async Task<ActionResult<List<Transport>>> GetByHarvestId(string harvestId)
        {
            var transports = await _transportService.GetByHarvestIdAsync(harvestId);
            return transports;
        }

        [HttpGet("factory/{factoryId}")]
        public async Task<ActionResult<List<Transport>>> GetByFactoryId(
            string factoryId,
            [FromQuery] bool? received = null)
        {
            var transports = await _transportService.GetByFactoryIdAsync(factoryId, received);
            return transports;
        }

        [HttpGet("batch/{batchNumber}")]
        public async Task<ActionResult<List<Transport>>> GetByBatchNumber(string batchNumber)
        {
            var transports = await _transportService.GetByBatchNumberAsync(batchNumber);
            return transports;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTransportDto newTransportDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var harvest = await _harvestService.GetByHarvestIdAsync(newTransportDto.HarvestId);
            if (harvest is null)
            {
                return BadRequest($"Harvest with HarvestId '{newTransportDto.HarvestId}' was not found.");
            }

            if (harvest.NumberOfBags.HasValue)
            {
                var existingForHarvest = await _transportService.GetByHarvestIdAsync(newTransportDto.HarvestId);
                var alreadyDispatched = existingForHarvest.Sum(t => t.NumberOfBags);
                var remainingBags = Math.Max(0, harvest.NumberOfBags.Value - alreadyDispatched);

                if (newTransportDto.NumberOfBags > remainingBags)
                {
                    return BadRequest($"NumberOfBags ({newTransportDto.NumberOfBags}) cannot exceed available harvested bags ({remainingBags} of {harvest.NumberOfBags.Value}).");
                }
            }

            var factory = await _factoryService.GetByFactoryIdAsync(newTransportDto.FactoryId);
            if (factory is null)
            {
                return BadRequest($"Factory with FactoryId '{newTransportDto.FactoryId}' was not found.");
            }

            var transportId = string.IsNullOrWhiteSpace(newTransportDto.TransportId)
                ? Guid.NewGuid().ToString()
                : newTransportDto.TransportId;

            var existingTransport = await _transportService.GetByTransportIdAsync(transportId);
            if (existingTransport != null)
            {
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = $"A transport record with TransportId '{transportId}' already exists.",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = HttpContext.Request.Path
                };
                return BadRequest(problem);
            }

            var now = DateTime.UtcNow;
            var newTransport = new Transport
            {
                TransportId = transportId,
                HarvestId = newTransportDto.HarvestId,
                FactoryId = newTransportDto.FactoryId,
                VehicleNumber = newTransportDto.VehicleNumber,
                NumberOfBags = newTransportDto.NumberOfBags,
                LoadedPhotoUrls = newTransportDto.LoadedPhotoUrls,
                DispatchSealPhotoUrl = newTransportDto.DispatchSealPhotoUrl,
                DispatchedAt = newTransportDto.DispatchedAt ?? now,
                Received = false,
                CreatedAt = now,
                UpdatedAt = now
            };

            try
            {
                await _transportService.CreateAsync(newTransport);
            }
            catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = $"A transport record with TransportId '{transportId}' already exists.",
                    Status = StatusCodes.Status409Conflict,
                    Instance = HttpContext.Request.Path
                };
                return Conflict(problem);
            }

            return CreatedAtAction(nameof(GetByTransportId), new { transportId = newTransport.TransportId }, newTransport);
        }

        [HttpPut("{transportId}/receive")]
        public async Task<IActionResult> Receive(string transportId, [FromBody] ReceiveTransportDto receiveDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existingTransport = await _transportService.GetByTransportIdAsync(transportId);
            if (existingTransport is null)
            {
                return NotFound();
            }

            if (existingTransport.Received)
            {
                return Conflict($"Transport '{transportId}' has already been received.");
            }

            var received = receiveDto.SealVerified;
            DateTime? receivedAt = received ? (receiveDto.ReceivedAt ?? DateTime.UtcNow) : null;
            // Always prefer authenticated UserId from JWT Actor claim over client-supplied value
            var actorUserId = User.GetActor();
            var verifiedBy = !string.IsNullOrWhiteSpace(actorUserId)
                ? actorUserId
                : receiveDto.VerifiedBy;

            const int maxAttempts = 5;
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                string? batchNumber = null;

                if (received)
                {
                    var candidate = attempt == 1 && !string.IsNullOrWhiteSpace(receiveDto.BatchNumber)
                        ? receiveDto.BatchNumber.Trim()
                        : null;

                    if (string.IsNullOrWhiteSpace(candidate) ||
                        (await _transportService.GetByBatchNumberAsync(candidate)).Count > 0)
                    {
                        do
                        {
                            var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
                            var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
                            candidate = $"BATCH-{datePart}-{suffix}";
                        }
                        while ((await _transportService.GetByBatchNumberAsync(candidate)).Count > 0);
                    }

                    batchNumber = candidate;
                }

                try
                {
                    await _transportService.ReceiveAsync(
                        transportId,
                        receiveDto.SealPhotoAtFactory,
                        receiveDto.SealVerified,
                        received,
                        batchNumber,
                        receivedAt,
                        verifiedBy);
                    break;
                }
                catch (MongoWriteException ex) when (received && ex.WriteError?.Category == ServerErrorCategory.DuplicateKey && attempt < maxAttempts)
                {
                    // Rare concurrent collision on unique batchNumber index — retry with a fresh batch number
                    continue;
                }
            }

            var updated = await _transportService.GetByTransportIdAsync(transportId);
            return Ok(updated);
        }

        [HttpPut("{transportId}")]
        public async Task<IActionResult> Update(string transportId, [FromBody] UpdateTransportDto updatedTransportDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existingTransport = await _transportService.GetByTransportIdAsync(transportId);
            if (existingTransport is null)
            {
                return NotFound();
            }

            var targetHarvestId = updatedTransportDto.HarvestId ?? existingTransport.HarvestId;
            var targetBags = updatedTransportDto.NumberOfBags ?? existingTransport.NumberOfBags;
            var harvest = await _harvestService.GetByHarvestIdAsync(targetHarvestId);
            if (harvest is null)
            {
                return BadRequest($"Harvest with HarvestId '{targetHarvestId}' was not found.");
            }

            if (harvest.NumberOfBags.HasValue)
            {
                var existingForHarvest = await _transportService.GetByHarvestIdAsync(targetHarvestId);
                var alreadyDispatched = existingForHarvest
                    .Where(t => t.TransportId != existingTransport.TransportId && t.Id != existingTransport.Id)
                    .Sum(t => t.NumberOfBags);
                var remainingBags = Math.Max(0, harvest.NumberOfBags.Value - alreadyDispatched);

                if (targetBags > remainingBags)
                {
                    return BadRequest($"NumberOfBags ({targetBags}) cannot exceed available harvested bags ({remainingBags} of {harvest.NumberOfBags.Value}).");
                }
            }

            if (updatedTransportDto.HarvestId != null) existingTransport.HarvestId = updatedTransportDto.HarvestId;
            if (updatedTransportDto.FactoryId != null) existingTransport.FactoryId = updatedTransportDto.FactoryId;
            if (updatedTransportDto.VehicleNumber != null) existingTransport.VehicleNumber = updatedTransportDto.VehicleNumber;
            if (updatedTransportDto.NumberOfBags.HasValue) existingTransport.NumberOfBags = updatedTransportDto.NumberOfBags.Value;
            if (updatedTransportDto.LoadedPhotoUrls != null) existingTransport.LoadedPhotoUrls = updatedTransportDto.LoadedPhotoUrls;
            if (updatedTransportDto.DispatchSealPhotoUrl != null) existingTransport.DispatchSealPhotoUrl = updatedTransportDto.DispatchSealPhotoUrl;
            if (updatedTransportDto.DispatchedAt.HasValue) existingTransport.DispatchedAt = updatedTransportDto.DispatchedAt.Value;
            if (updatedTransportDto.SealPhotoAtFactory != null) existingTransport.SealPhotoAtFactory = updatedTransportDto.SealPhotoAtFactory;
            if (updatedTransportDto.SealVerified.HasValue) existingTransport.SealVerified = updatedTransportDto.SealVerified;
            if (updatedTransportDto.Received.HasValue) existingTransport.Received = updatedTransportDto.Received.Value;
            if (updatedTransportDto.BatchNumber != null) existingTransport.BatchNumber = updatedTransportDto.BatchNumber;
            if (updatedTransportDto.ReceivedAt.HasValue) existingTransport.ReceivedAt = updatedTransportDto.ReceivedAt;
            if (updatedTransportDto.VerifiedBy != null) existingTransport.VerifiedBy = updatedTransportDto.VerifiedBy;

            await _transportService.UpdateAsync(transportId, existingTransport);
            return NoContent();
        }

        [HttpDelete("{transportId}")]
        public async Task<IActionResult> Delete(string transportId)
        {
            var existingTransport = await _transportService.GetByTransportIdAsync(transportId);

            if (existingTransport is null)
            {
                return NotFound();
            }

            await _transportService.RemoveAsync(transportId);
            return NoContent();
        }
    }
}
