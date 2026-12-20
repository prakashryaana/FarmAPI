namespace FarmAPI.Models.Dtos
{
    public class UpdateFactoryDto
    {
        public string? Name { get; set; }

        public string? Location { get; set; }

        public FactoryGeoLocation? GeoLocation { get; set; }
    }
}
