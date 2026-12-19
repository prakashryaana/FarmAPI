using FarmAPI.Models;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace FarmAPI.Services
{
    public class HarvestService
    {
        private readonly IMongoCollection<Harvest> _harvestCollection;

        public HarvestService(IDatabaseFactory db, IOptions<FarmGrowDatabaseSettings> settings)
        {
            _harvestCollection = db.FarmGrow.GetCollection<Harvest>(settings.Value.HarvestCollectionName);
        }

        private FilterDefinition<Harvest> BuildHarvestIdentifierFilter(string harvestId)
        {
            if (ObjectId.TryParse(harvestId, out _))
            {
                return Builders<Harvest>.Filter.Or(
                    Builders<Harvest>.Filter.Eq(x => x.HarvestId, harvestId),
                    Builders<Harvest>.Filter.Eq(x => x.Id, harvestId)
                );
            }

            return Builders<Harvest>.Filter.Eq(x => x.HarvestId, harvestId);
        }

        public async Task<List<Harvest>> GetAsync() =>
            await _harvestCollection
                .Find(_ => true)
                .SortByDescending(x => x.HarvestDate)
                .ToListAsync();

        public async Task<Harvest?> GetByHarvestIdAsync(string harvestId)
        {
            var filter = BuildHarvestIdentifierFilter(harvestId);
            return await _harvestCollection.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<List<Harvest>> GetByFarmIdAsync(string farmId) =>
            await _harvestCollection.Find(x => x.FarmId == farmId).ToListAsync();

        public async Task<List<Harvest>> GetByCropIdAsync(string cropId) =>
            await _harvestCollection.Find(x => x.CropId == cropId).ToListAsync();

        public async Task<List<Harvest>> GetByFarmIdAndCropIdAsync(string farmId, string cropId) =>
            await _harvestCollection.Find(x => x.FarmId == farmId && x.CropId == cropId).ToListAsync();

        public async Task<List<Harvest>> GetByHarvestDateRangeAsync(DateTime? startDate, DateTime? endDate)
        {
            var builder = Builders<Harvest>.Filter;
            var filters = new List<FilterDefinition<Harvest>>
            {
                builder.Ne(x => x.HarvestDate, null)
            };

            if (startDate.HasValue)
                filters.Add(builder.Gte(x => x.HarvestDate, startDate.Value));

            if (endDate.HasValue)
                filters.Add(builder.Lte(x => x.HarvestDate, endDate.Value));

            return await _harvestCollection
                .Find(builder.And(filters))
                .SortByDescending(x => x.HarvestDate)
                .ToListAsync();
        }

        public async Task CreateAsync(Harvest newHarvest) =>
            await _harvestCollection.InsertOneAsync(newHarvest);

        public async Task UpdateAsync(string harvestId, Harvest updatedHarvest)
        {
            var filter = BuildHarvestIdentifierFilter(harvestId);

            var update = Builders<Harvest>.Update
                .Set(x => x.FarmId, updatedHarvest.FarmId)
                .Set(x => x.CropId, updatedHarvest.CropId)
                .Set(x => x.SowingDate, updatedHarvest.SowingDate)
                .Set(x => x.Yield, updatedHarvest.Yield)
                .Set(x => x.NumberOfBags, updatedHarvest.NumberOfBags)
                .Set(x => x.HarvestDate, updatedHarvest.HarvestDate)
                .Set(x => x.EstimatedHarvestDate, updatedHarvest.EstimatedHarvestDate)
                .Set(x => x.EstimatedYield, updatedHarvest.EstimatedYield)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            await _harvestCollection.UpdateOneAsync(filter, update);
        }

        public async Task RemoveAsync(string harvestId)
        {
            var filter = BuildHarvestIdentifierFilter(harvestId);
            await _harvestCollection.DeleteOneAsync(filter);
        }
    }
}
