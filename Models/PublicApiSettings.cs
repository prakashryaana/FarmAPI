namespace FarmAPI.Models
{
    public class PublicApiSettings
    {
        public string HeaderName { get; set; } = "X-API-Key";
        public List<ApiKeyClient> ApiKeys { get; set; } = new();
    }

    public class ApiKeyClient
    {
        public string Name { get; set; } = null!;
        public string Key { get; set; } = null!;
        public bool IsActive { get; set; } = true;
    }
}
