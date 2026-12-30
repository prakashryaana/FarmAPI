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
    public class ProcessingController : ControllerBase
    {
        private readonly ProcessingService _processingService;
        private readonly TransportService _transportService;
        private readonly HarvestService _harvestService;
        private readonly FactoryService _factoryService;
        private readonly FarmService _farmService;
        private readonly CropService _cropService;
        private readonly OwnerService _ownerService;
        private readonly UserRepository _userRepository;

        public ProcessingController(
            ProcessingService processingService,
            TransportService transportService,
            HarvestService harvestService,
            FactoryService factoryService,
            FarmService farmService,
            CropService cropService,
            OwnerService ownerService,
            UserRepository userRepository)
        {
            _processingService = processingService;
            _transportService = transportService;
            _harvestService = harvestService;
            _factoryService = factoryService;
            _farmService = farmService;
            _cropService = cropService;
            _ownerService = ownerService;
            _userRepository = userRepository;
        }

        [HttpGet]
        public async Task<ActionResult<List<Processing>>> Get([FromQuery] string? status = null)
        {
            string? normalizedStatus = null;
            if (!string.IsNullOrWhiteSpace(status))
            {
                normalizedStatus = ProcessingStatus.Normalize(status);
                if (normalizedStatus is null)
                {
                    return BadRequest($"Invalid status '{status}'. Allowed values are '{ProcessingStatus.InProgress}' or '{ProcessingStatus.Finished}'.");
                }
            }

            return await _processingService.GetAsync(normalizedStatus);
        }

        [HttpGet("{processingId}")]
        public async Task<ActionResult<Processing>> GetByProcessingId(string processingId)
        {
            var item = await _processingService.GetByProcessingIdAsync(processingId);
            if (item is null)
            {
                return NotFound();
            }

            return item;
        }

        [HttpGet("batch/{batchNumber}")]
        public async Task<ActionResult<List<Processing>>> GetByBatchNumber(string batchNumber)
        {
            var items = await _processingService.GetByBatchNumberAsync(batchNumber);
            return items;
        }

        [HttpGet("trace/{batchNumber}")]
        public async Task<ActionResult<BatchTraceDto>> TraceByBatchNumber(string batchNumber)
        {
            if (string.IsNullOrWhiteSpace(batchNumber))
            {
                return BadRequest("BatchNumber is required.");
            }

            var cleanBatch = batchNumber.Trim();
            var transports = await _transportService.GetByBatchNumberAsync(cleanBatch);
            var transport = transports.FirstOrDefault(t => t.Received) ?? transports.FirstOrDefault();

            var processingList = await _processingService.GetByBatchNumberAsync(cleanBatch);
            var processing = processingList.FirstOrDefault();

            if (transport is null && processing is null)
            {
                return NotFound($"No batch record found for BatchNumber '{cleanBatch}'.");
            }

            var trace = new BatchTraceDto
            {
                BatchNumber = cleanBatch
            };

            if (transport != null)
            {
                string? verifiedByName = null;
                if (!string.IsNullOrWhiteSpace(transport.VerifiedBy))
                {
                    var verifier = await _userRepository.GetByUserIdAsync(transport.VerifiedBy)
                        ?? (MongoDB.Bson.ObjectId.TryParse(transport.VerifiedBy, out _)
                            ? await _userRepository.GetByIdAsync(transport.VerifiedBy)
                            : null);
                    verifiedByName = !string.IsNullOrWhiteSpace(verifier?.Name)
                        ? verifier.Name
                        : transport.VerifiedBy;
                }

                trace.Transport = new BatchTraceTransportDto
                {
                    TransportId = transport.TransportId,
                    VehicleNumber = transport.VehicleNumber,
                    NumberOfBags = transport.NumberOfBags,
                    DispatchedAt = transport.DispatchedAt,
                    Received = transport.Received,
                    ReceivedAt = transport.ReceivedAt,
                    SealVerified = transport.SealVerified,
                    VerifiedBy = transport.VerifiedBy,
                    VerifiedByName = verifiedByName,
                    LoadedPhotoUrls = transport.LoadedPhotoUrls ?? new List<string>(),
                    DispatchSealPhotoUrl = transport.DispatchSealPhotoUrl,
                    SealPhotoAtFactory = transport.SealPhotoAtFactory
                };

                if (!string.IsNullOrWhiteSpace(transport.FactoryId))
                {
                    var factory = await _factoryService.GetByFactoryIdAsync(transport.FactoryId);
                    if (factory != null)
                    {
                        trace.Factory = new BatchTraceFactoryDto
                        {
                            FactoryId = factory.FactoryId,
                            Name = factory.Name,
                            Location = factory.Location
                        };
                    }
                }

                if (!string.IsNullOrWhiteSpace(transport.HarvestId))
                {
                    var harvest = await _harvestService.GetByHarvestIdAsync(transport.HarvestId);
                    if (harvest != null)
                    {
                        trace.Harvest = new BatchTraceHarvestDto
                        {
                            HarvestId = harvest.HarvestId,
                            SowingDate = harvest.SowingDate,
                            HarvestDate = harvest.HarvestDate,
                            EstimatedHarvestDate = harvest.EstimatedHarvestDate,
                            Yield = harvest.Yield,
                            EstimatedYield = harvest.EstimatedYield,
                            NumberOfBags = harvest.NumberOfBags ?? 0
                        };

                        if (!string.IsNullOrWhiteSpace(harvest.FarmId))
                        {
                            var farm = await _farmService.GetAsync(harvest.FarmId);
                            if (farm != null)
                            {
                                string? ownerName = null;
                                if (!string.IsNullOrWhiteSpace(farm.FarmOwnerId))
                                {
                                    var owner = await _ownerService.GetAsync(farm.FarmOwnerId);
                                    ownerName = owner?.OwnerName;
                                }

                                trace.Farm = new BatchTraceFarmDto
                                {
                                    FarmId = farm.FarmId,
                                    FarmName = farm.FarmName,
                                    OwnerName = ownerName,
                                    Village = farm.Address?.Village,
                                    District = farm.Address?.District,
                                    State = farm.Address?.State
                                };
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(harvest.CropId))
                        {
                            var crop = await _cropService.GetByCropIdAsync(harvest.CropId);
                            if (crop != null)
                            {
                                trace.Crop = new BatchTraceCropDto
                                {
                                    CropId = crop.CropId,
                                    CropName = crop.CropName,
                                    DateOfSowing = crop.DateOfSowing,
                                    ExpectedYield = crop.ExpectedYield,
                                    ProbableHarvestDate = crop.ProbableHarvestDate
                                };
                            }
                        }
                    }
                }
            }

            if (processing != null)
            {
                double? recoveryPct = null;
                if (processing.StartWeight > 0 && processing.EndWeight.HasValue)
                {
                    recoveryPct = Math.Round((processing.EndWeight.Value / processing.StartWeight) * 100.0, 1);
                }

                trace.Processing = new BatchTraceProcessingDto
                {
                    ProcessingId = processing.ProcessingId,
                    ProcessingDate = processing.ProcessingDate,
                    StartDateTime = processing.StartDateTime,
                    FinishDateTime = processing.FinishDateTime,
                    StartWeight = processing.StartWeight,
                    EndWeight = processing.EndWeight,
                    RecoveryPercent = recoveryPct,
                    Status = processing.Status,
                    CurcuminTestCertificateUrl = processing.CurcuminTestCertificateUrl,
                    CreatedAt = processing.CreatedAt,
                    UpdatedAt = processing.UpdatedAt
                };
            }

            return Ok(trace);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProcessingDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var cleanBatch = dto.BatchNumber.Trim();
            var matchingTransports = await _transportService.GetByBatchNumberAsync(cleanBatch);
            if (!matchingTransports.Any(t => t.Received))
            {
                return BadRequest($"No received factory transport batch found with BatchNumber '{cleanBatch}'.");
            }

            var existingForBatch = await _processingService.GetByBatchNumberAsync(cleanBatch);
            if (existingForBatch.Any())
            {
                return BadRequest($"Batch '{cleanBatch}' is already in processing.");
            }

            var status = string.IsNullOrWhiteSpace(dto.Status)
                ? ProcessingStatus.InProgress
                : ProcessingStatus.Normalize(dto.Status);

            if (status is null)
            {
                return BadRequest($"Invalid status '{dto.Status}'. Allowed values are '{ProcessingStatus.InProgress}' or '{ProcessingStatus.Finished}'.");
            }

            if (dto.FinishDateTime.HasValue && dto.FinishDateTime.Value < dto.StartDateTime)
            {
                return BadRequest("FinishDateTime cannot be earlier than StartDateTime.");
            }

            var processingId = string.IsNullOrWhiteSpace(dto.ProcessingId)
                ? $"PROC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}"
                : dto.ProcessingId.Trim();

            var existing = await _processingService.GetByProcessingIdAsync(processingId);
            if (existing != null)
            {
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = $"A processing record with ProcessingId '{processingId}' already exists.",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = HttpContext.Request.Path
                };
                return BadRequest(problem);
            }

            var actor = User.GetActor();
            var now = DateTime.UtcNow;
            var certUrl = status == ProcessingStatus.Finished && !string.IsNullOrWhiteSpace(dto.CurcuminTestCertificateUrl)
                ? dto.CurcuminTestCertificateUrl.Trim()
                : null;

            var newProcessing = new Processing
            {
                ProcessingId = processingId,
                BatchNumber = cleanBatch,
                ProcessingDate = dto.ProcessingDate,
                StartDateTime = dto.StartDateTime,
                FinishDateTime = dto.FinishDateTime,
                StartWeight = dto.StartWeight,
                EndWeight = dto.EndWeight,
                Status = status,
                CurcuminTestCertificateUrl = certUrl,
                CreatedBy = actor,
                UpdatedBy = actor,
                CreatedAt = now,
                UpdatedAt = now
            };

            try
            {
                await _processingService.CreateAsync(newProcessing);
            }
            catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                var isBatchDup = ex.Message.Contains("batchNumber", StringComparison.OrdinalIgnoreCase);
                var problem = new ProblemDetails
                {
                    Title = "Item already exists",
                    Detail = isBatchDup
                        ? $"Batch '{cleanBatch}' is already in processing."
                        : $"A processing record with ProcessingId '{processingId}' already exists.",
                    Status = StatusCodes.Status409Conflict,
                    Instance = HttpContext.Request.Path
                };
                return Conflict(problem);
            }

            return CreatedAtAction(nameof(GetByProcessingId), new { processingId = newProcessing.ProcessingId }, newProcessing);
        }

        [HttpPut("{processingId}")]
        public async Task<IActionResult> Update(string processingId, [FromBody] UpdateProcessingDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existing = await _processingService.GetByProcessingIdAsync(processingId);
            if (existing is null)
            {
                return NotFound();
            }

            if (dto.Status != null)
            {
                var normalized = ProcessingStatus.Normalize(dto.Status);
                if (normalized is null)
                {
                    return BadRequest($"Invalid status '{dto.Status}'. Allowed values are '{ProcessingStatus.InProgress}' or '{ProcessingStatus.Finished}'.");
                }
                existing.Status = normalized;
            }

            if (dto.ProcessingDate.HasValue) existing.ProcessingDate = dto.ProcessingDate.Value;
            if (dto.StartDateTime.HasValue) existing.StartDateTime = dto.StartDateTime.Value;
            if (dto.FinishDateTime.HasValue) existing.FinishDateTime = dto.FinishDateTime;
            if (dto.StartWeight.HasValue) existing.StartWeight = dto.StartWeight.Value;
            if (dto.EndWeight.HasValue) existing.EndWeight = dto.EndWeight;

            if (existing.FinishDateTime.HasValue && existing.FinishDateTime.Value < existing.StartDateTime)
            {
                return BadRequest("FinishDateTime cannot be earlier than StartDateTime.");
            }

            if (existing.Status == ProcessingStatus.Finished)
            {
                if (dto.CurcuminTestCertificateUrl != null)
                {
                    existing.CurcuminTestCertificateUrl = string.IsNullOrWhiteSpace(dto.CurcuminTestCertificateUrl)
                        ? null
                        : dto.CurcuminTestCertificateUrl.Trim();
                }
            }
            else
            {
                existing.CurcuminTestCertificateUrl = null;
            }

            existing.UpdatedBy = User.GetActor();

            await _processingService.UpdateAsync(processingId, existing);
            return NoContent();
        }

        [HttpPut("{processingId}/status")]
        public async Task<IActionResult> UpdateStatus(string processingId, [FromBody] UpdateProcessingStatusDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existing = await _processingService.GetByProcessingIdAsync(processingId);
            if (existing is null)
            {
                return NotFound();
            }

            var normalized = ProcessingStatus.Normalize(dto.Status);
            if (normalized is null)
            {
                return BadRequest($"Invalid status '{dto.Status}'. Allowed values are '{ProcessingStatus.InProgress}' or '{ProcessingStatus.Finished}'.");
            }

            var finishDateTime = dto.FinishDateTime ?? existing.FinishDateTime;
            if (normalized == ProcessingStatus.Finished && !finishDateTime.HasValue)
            {
                finishDateTime = DateTime.UtcNow;
            }

            if (finishDateTime.HasValue && finishDateTime.Value < existing.StartDateTime)
            {
                return BadRequest("FinishDateTime cannot be earlier than StartDateTime.");
            }

            var endWeight = dto.EndWeight ?? existing.EndWeight;
            string? certUrl = normalized == ProcessingStatus.Finished
                ? (dto.CurcuminTestCertificateUrl != null
                    ? (string.IsNullOrWhiteSpace(dto.CurcuminTestCertificateUrl) ? null : dto.CurcuminTestCertificateUrl.Trim())
                    : existing.CurcuminTestCertificateUrl)
                : null;

            await _processingService.UpdateStatusAsync(
                processingId,
                normalized,
                finishDateTime,
                endWeight,
                certUrl,
                User.GetActor());

            var updated = await _processingService.GetByProcessingIdAsync(processingId);
            return Ok(updated);
        }

        [HttpDelete("{processingId}")]
        public async Task<IActionResult> Delete(string processingId)
        {
            var existing = await _processingService.GetByProcessingIdAsync(processingId);
            if (existing is null)
            {
                return NotFound();
            }

            await _processingService.RemoveAsync(processingId);
            return NoContent();
        }
    }
}
