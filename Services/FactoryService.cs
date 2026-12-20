using FarmAPI.Models;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace FarmAPI.Services
{
    public class FactoryService
    {
        private readonly IMongoCollection<Factory> _factoryCollection;

        public FactoryService(IDatabaseFactory db, IOptions<FarmGrowDatabaseSettings> settings)
        {
            _factoryCollection = db.FarmGrow.GetCollection<Factory>(settings.Value.FactoryCollectionName);
        }

        private FilterDefinition<Factory> BuildFactoryIdentifierFilter(string factoryId)
        {
            if (ObjectId.TryParse(factoryId, out _))
            {
                return Builders<Factory>.Filter.Or(
                    Builders<Factory>.Filter.Eq(x => x.FactoryId, factoryId),
                    Builders<Factory>.Filter.Eq(x => x.Id, factoryId)
                );
            }

            return Builders<Factory>.Filter.Eq(x => x.FactoryId, factoryId);
        }

        public async Task<List<Factory>> GetAsync() =>
            await _factoryCollection
                .Find(_ => true)
                .SortBy(x => x.Name)
                .ToListAsync();

        public async Task<Factory?> GetByFactoryIdAsync(string factoryId)
        {
            var filter = BuildFactoryIdentifierFilter(factoryId);
            return await _factoryCollection.Find(filter).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(Factory newFactory) =>
            await _factoryCollection.InsertOneAsync(newFactory);

        public async Task UpdateAsync(string factoryId, Factory updatedFactory)
        {
            var filter = BuildFactoryIdentifierFilter(factoryId);

            var update = Builders<Factory>.Update
                .Set(x => x.Name, updatedFactory.Name)
                .Set(x => x.Location, updatedFactory.Location)
                .Set(x => x.GeoLocation, updatedFactory.GeoLocation)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            await _factoryCollection.UpdateOneAsync(filter, update);
        }

        public async Task RemoveAsync(string factoryId)
        {
            var filter = BuildFactoryIdentifierFilter(factoryId);
            await _factoryCollection.DeleteOneAsync(filter);
        }
    }
}
