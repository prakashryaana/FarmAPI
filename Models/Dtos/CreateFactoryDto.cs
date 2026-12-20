using System.ComponentModel.DataAnnotations;

namespace FarmAPI.Models.Dtos
{
    public class CreateFactoryDto
    {
        public string? FactoryId { get; set; }

        [Required]
        public required string Name { get; set; }

        [Required]
        public required string Location { get; set; }

        [Required]
        public required FactoryGeoLocation GeoLocation { get; set; }
    }
}
