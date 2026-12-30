using FarmAPI.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FarmAPI.Services
{
    public class OwnerService
    {
        private readonly IMongoCollection<Owner> _ownerCollection;
        public OwnerService(IDatabaseFactory db, IOptions<FarmGrowDatabaseSettings> settings)
        {
            _ownerCollection = db.FarmGrow.GetCollection<Owner>(settings.Value.OwnerCollectionName);
        }

        public async Task<List<Owner>> GetAsync() =>
            await _ownerCollection.Find(_ => true).ToListAsync();

        public async Task<List<OwnerPartial>> GetAllFarmOwnersNameAsync()
        {
            var projections = Builders<Owner>.Projection
                .Include(o => o.OwnerId)
                .Include(o => o.OwnerName)
                .Exclude("_id");
            var owners = await _ownerCollection.Find(_ => true).Project<OwnerPartial>(projections).ToListAsync();
            return owners;
        }

        public async Task<Owner?> GetAsync(string id) =>
            await _ownerCollection.Find(x => x.OwnerId == id).FirstOrDefaultAsync();

        public async Task<Owner?> GetAsyncByName(string name) =>
            await _ownerCollection.Find(x => x.OwnerName.ToLower() == name.ToLower()).FirstOrDefaultAsync();

        public async Task<Owner?> GetAsyncByMobile(string mobile) =>
            await _ownerCollection.Find(x => x.ContactNumber.ToLower() == mobile.ToLower()).FirstOrDefaultAsync();

        public async Task<Owner?> GetByFarmerIdOrMobileAsync(string? farmerId, string? mobile)
        {
            if (!string.IsNullOrWhiteSpace(farmerId))
            {
                var trimmedId = farmerId.Trim();
                var idFilters = new List<FilterDefinition<Owner>>
                {
                    Builders<Owner>.Filter.Eq(x => x.OwnerId, trimmedId),
                    Builders<Owner>.Filter.Eq(x => x.UserId, trimmedId)
                };

                if (MongoDB.Bson.ObjectId.TryParse(trimmedId, out _))
                {
                    idFilters.Add(Builders<Owner>.Filter.Eq(x => x.Id, trimmedId));
                }

                var byId = await _ownerCollection.Find(Builders<Owner>.Filter.Or(idFilters)).FirstOrDefaultAsync();
                if (byId != null)
                    return byId;
            }

            if (!string.IsNullOrWhiteSpace(mobile))
            {
                var trimmedMobile = mobile.Trim();
                var digitsOnly = new string(trimmedMobile.Where(char.IsDigit).ToArray());

                var mobileCandidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { trimmedMobile };
                if (!string.IsNullOrEmpty(digitsOnly))
                {
                    mobileCandidates.Add(digitsOnly);
                    if (digitsOnly.Length == 10)
                    {
                        mobileCandidates.Add("+91" + digitsOnly);
                        mobileCandidates.Add("91" + digitsOnly);
                    }
                    else if (digitsOnly.Length == 12 && digitsOnly.StartsWith("91"))
                    {
                        var last10 = digitsOnly.Substring(2);
                        mobileCandidates.Add(last10);
                        mobileCandidates.Add("+" + digitsOnly);
                    }
                }

                var candidateList = mobileCandidates.ToList();
                var mobileFilter = Builders<Owner>.Filter.Or(
                    Builders<Owner>.Filter.In(x => x.ContactNumber, candidateList),
                    Builders<Owner>.Filter.In(x => x.AlternateContactNumber, candidateList)
                );

                return await _ownerCollection.Find(mobileFilter).FirstOrDefaultAsync();
            }

            return null;
        }

        public async Task<List<OwnerPartial>> SearchOwnersAsync(string searchTerm)
        {
            var projection = Builders<Owner>.Projection
                .Include(o => o.OwnerId)
                .Include(o => o.OwnerName)
                .Exclude("_id");

            var filter = Builders<Owner>.Filter.Or(
                Builders<Owner>.Filter.Regex(x => x.OwnerId, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                Builders<Owner>.Filter.Regex(x => x.OwnerName, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                Builders<Owner>.Filter.Regex(x => x.ContactNumber, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i"))
            );

            var owners = await _ownerCollection.Find(filter).Project<OwnerPartial>(projection).ToListAsync();
            return owners;
        }

        public async Task CreateAsync(Owner newOwner) =>
            await _ownerCollection.InsertOneAsync(newOwner);

        public async Task UpdateAsync(string id, Owner updatedOwner) =>
            await _ownerCollection.ReplaceOneAsync(x => x.OwnerId == id, updatedOwner);
        public async Task UpdateAsyncByFilterUpdateDefinitions(FilterDefinition<Owner>? filter, UpdateDefinition<Owner>? update)
        {
            await _ownerCollection.UpdateOneAsync(filter, update);
        }

        public async Task RemoveAsync(string id) =>
            await _ownerCollection.DeleteOneAsync(x => x.OwnerId == id);
    }
}