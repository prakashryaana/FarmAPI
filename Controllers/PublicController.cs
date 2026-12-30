using FarmAPI.Models;
using FarmAPI.Models.Dtos;
using FarmAPI.Services;
using FarmAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmAPI.Controllers
{
    [AllowAnonymous]
    [ApiKeyAuth]
    [ApiController]
    [Route("api/public")]
    public class PublicController : ControllerBase
    {
        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".heif", ".svg"
        };

        private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp3", ".wav", ".m4a", ".aac", ".flac", ".ogg", ".opus", ".amr", ".webm"
        };

        private readonly OwnerService _ownerService;
        private readonly FarmService _farmService;
        private readonly CropService _cropService;
        private readonly ActivityService _activityService;
        private readonly ObservationService _observationService;
        private readonly UserRepository _userRepository;

        public PublicController(
            OwnerService ownerService,
            FarmService farmService,
            CropService cropService,
            ActivityService activityService,
            ObservationService observationService,
            UserRepository userRepository)
        {
            _ownerService = ownerService;
            _farmService = farmService;
            _cropService = cropService;
            _activityService = activityService;
            _observationService = observationService;
            _userRepository = userRepository;
        }

        /// <summary>
        /// Public endpoint returning farm activities and observations for a farm owner
        /// identified by farmOwnerId (ownerId / userId) or mobile number.
        /// Includes attachment counts (image, audio) only — excludes messages and file URLs.
        /// </summary>
        [HttpGet("farmer-activity")]
        public async Task<ActionResult<PublicFarmerActivityResponseDto>> GetFarmerActivity(
            [FromQuery] string? farmOwnerId,
            [FromQuery] string? mobile)
        {
            if (string.IsNullOrWhiteSpace(farmOwnerId) && string.IsNullOrWhiteSpace(mobile))
            {
                return BadRequest("Please provide either 'farmOwnerId' or 'mobile'.");
            }

            var owner = await _ownerService.GetByFarmerIdOrMobileAsync(farmOwnerId, mobile);

            // Fallback: resolve via Users collection by mobile if Owner contact format differs
            if (owner is null && !string.IsNullOrWhiteSpace(mobile))
            {
                var user = await _userRepository.GetByMobileAsync(mobile.Trim());
                if (user != null && !string.IsNullOrWhiteSpace(user.UserId))
                {
                    owner = await _ownerService.GetByFarmerIdOrMobileAsync(user.UserId, null);
                }
            }

            if (owner is null)
            {
                return NotFound("Farm owner not found for the provided farmOwnerId or mobile number.");
            }

            var farms = await _farmService.GetByOwnerIdAsync(owner.OwnerId);
            var farmIds = farms.Select(f => f.FarmId).ToList();

            var crops = await _cropService.GetByFarmIdsAsync(farmIds);
            var cropLookup = crops
                .Where(c => !string.IsNullOrWhiteSpace(c.CropId))
                .GroupBy(c => c.CropId)
                .ToDictionary(g => g.Key, g => g.First());

            var cropIds = cropLookup.Keys.ToList();

            var activities = await _activityService.GetByCropIdsAsync(cropIds);
            var observations = await _observationService.GetByCropIdsAsync(cropIds);

            var activitiesByFarm = activities
                .Where(a => cropLookup.ContainsKey(a.CropId))
                .GroupBy(a => cropLookup[a.CropId].FarmId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var observationsByFarm = observations
                .Where(o => cropLookup.ContainsKey(o.CropId))
                .GroupBy(o => cropLookup[o.CropId].FarmId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var farmDtos = new List<PublicFarmActivityDto>();
            var overallSummary = new PublicAttachmentSummaryDto();

            foreach (var farm in farms)
            {
                var farmActivities = activitiesByFarm.TryGetValue(farm.FarmId, out var acts)
                    ? acts
                    : new List<Activity>();

                var farmObservations = observationsByFarm.TryGetValue(farm.FarmId, out var obs)
                    ? obs
                    : new List<Observation>();

                var farmAttachmentSummary = new PublicAttachmentSummaryDto();

                var activityDtos = farmActivities.Select(a =>
                {
                    var attachmentSummary = BuildAttachmentSummary(
                        (a.ImageUrl, "image"));

                    MergeSummary(farmAttachmentSummary, attachmentSummary);

                    return new PublicActivityItemDto
                    {
                        ActivityId = a.ActivityId,
                        CropId = a.CropId,
                        CropName = cropLookup.TryGetValue(a.CropId, out var crop) ? crop.CropName : null,
                        ActivityType = a.ActivityType,
                        ProductName = a.ProductName,
                        Quantity = a.Quantity,
                        CreatedAt = a.CreatedAt,
                        Attachments = attachmentSummary
                    };
                }).ToList();

                var observationDtos = farmObservations.Select(o =>
                {
                    var attachmentSummary = BuildAttachmentSummary(
                        (o.ImageUrl, "image"),
                        (o.VoiceNoteUrl, "audio"));

                    MergeSummary(farmAttachmentSummary, attachmentSummary);

                    return new PublicObservationItemDto
                    {
                        ObservationId = o.ObservationId,
                        CropId = o.CropId,
                        CropName = cropLookup.TryGetValue(o.CropId, out var crop) ? crop.CropName : null,
                        ObservationType = o.ObservationType,
                        CreatedAt = o.CreatedAt,
                        Attachments = attachmentSummary
                    };
                }).ToList();

                MergeSummary(overallSummary, farmAttachmentSummary);

                farmDtos.Add(new PublicFarmActivityDto
                {
                    FarmId = farm.FarmId,
                    FarmName = farm.FarmName,
                    TotalActivities = activityDtos.Count,
                    TotalObservations = observationDtos.Count,
                    AttachmentSummary = farmAttachmentSummary,
                    Activities = activityDtos,
                    Observations = observationDtos
                });
            }

            var response = new PublicFarmerActivityResponseDto
            {
                FarmOwnerId = owner.OwnerId,
                FarmOwnerName = owner.OwnerName,
                TotalFarms = farmDtos.Count,
                TotalActivities = farmDtos.Sum(f => f.TotalActivities),
                TotalObservations = farmDtos.Sum(f => f.TotalObservations),
                AttachmentSummary = overallSummary,
                Farms = farmDtos
            };

            return Ok(response);
        }

        private static PublicAttachmentSummaryDto BuildAttachmentSummary(
            params (string? RawValue, string DefaultType)[] fields)
        {
            var summary = new PublicAttachmentSummaryDto();

            foreach (var (rawValue, defaultType) in fields)
            {
                if (string.IsNullOrWhiteSpace(rawValue))
                    continue;

                var entries = rawValue.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var entry in entries)
                {
                    var mediaType = ClassifyMediaType(entry, defaultType);
                    switch (mediaType)
                    {
                        case "image":
                            summary.ImageCount++;
                            break;
                        case "audio":
                            summary.AudioCount++;
                            break;
                    }
                    summary.TotalCount++;
                }
            }

            return summary;
        }

        private static string ClassifyMediaType(string value, string defaultType)
        {
            var clean = value.Split('?', '#')[0].Trim();
            var ext = Path.GetExtension(clean);

            if (string.IsNullOrEmpty(ext))
                return defaultType;

            if (ImageExtensions.Contains(ext))
                return "image";

            if (AudioExtensions.Contains(ext))
                return "audio";

            return defaultType;
        }

        private static void MergeSummary(PublicAttachmentSummaryDto target, PublicAttachmentSummaryDto source)
        {
            target.TotalCount += source.TotalCount;
            target.ImageCount += source.ImageCount;
            target.AudioCount += source.AudioCount;
        }
    }
}
