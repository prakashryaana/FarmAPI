using FarmAPI.Models;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace FarmAPI.Services
{
    public class TransportService
    {
        private readonly IMongoCollection<Transport> _transportCollection;

        public TransportService(IDatabaseFactory db, IOptions<FarmGrowDatabaseSettings> settings)
        {
            _transportCollection = db.FarmGrow.GetCollection<Transport>(settings.Value.TransportCollectionName);
        }

        private FilterDefinition<Transport> BuildTransportIdentifierFilter(string transportId)
        {
            if (ObjectId.TryParse(transportId, out _))
            {
                return Builders<Transport>.Filter.Or(
                    Builders<Transport>.Filter.Eq(x => x.TransportId, transportId),
                    Builders<Transport>.Filter.Eq(x => x.Id, transportId)
                );
            }

            return Builders<Transport>.Filter.Eq(x => x.TransportId, transportId);
        }

        public async Task<List<Transport>> GetAsync() =>
            await _transportCollection
                .Find(_ => true)
                .SortByDescending(x => x.DispatchedAt)
                .ToListAsync();

        public async Task<Transport?> GetByTransportIdAsync(string transportId)
        {
            var filter = BuildTransportIdentifierFilter(transportId);
            return await _transportCollection.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<List<Transport>> GetByHarvestIdAsync(string harvestId) =>
            await _transportCollection
                .Find(x => x.HarvestId == harvestId)
                .SortByDescending(x => x.DispatchedAt)
                .ToListAsync();

        public async Task<List<Transport>> GetByFactoryIdAsync(string factoryId, bool? received = null)
        {
            var builder = Builders<Transport>.Filter;
            var filter = builder.Eq(x => x.FactoryId, factoryId);

            if (received.HasValue)
            {
                filter = builder.And(filter, builder.Eq(x => x.Received, received.Value));
            }

            return await _transportCollection
                .Find(filter)
                .SortByDescending(x => x.DispatchedAt)
                .ToListAsync();
        }

        public async Task<List<Transport>> GetByBatchNumberAsync(string batchNumber) =>
            await _transportCollection
                .Find(x => x.BatchNumber == batchNumber)
                .ToListAsync();

        public async Task CreateAsync(Transport newTransport) =>
            await _transportCollection.InsertOneAsync(newTransport);

        public async Task UpdateAsync(string transportId, Transport updatedTransport)
        {
            var filter = BuildTransportIdentifierFilter(transportId);

            var update = Builders<Transport>.Update
                .Set(x => x.HarvestId, updatedTransport.HarvestId)
                .Set(x => x.FactoryId, updatedTransport.FactoryId)
                .Set(x => x.VehicleNumber, updatedTransport.VehicleNumber)
                .Set(x => x.NumberOfBags, updatedTransport.NumberOfBags)
                .Set(x => x.LoadedPhotoUrls, updatedTransport.LoadedPhotoUrls)
                .Set(x => x.DispatchSealPhotoUrl, updatedTransport.DispatchSealPhotoUrl)
                .Set(x => x.DispatchedAt, updatedTransport.DispatchedAt)
                .Set(x => x.SealPhotoAtFactory, updatedTransport.SealPhotoAtFactory)
                .Set(x => x.SealVerified, updatedTransport.SealVerified)
                .Set(x => x.Received, updatedTransport.Received)
                .Set(x => x.BatchNumber, updatedTransport.BatchNumber)
                .Set(x => x.ReceivedAt, updatedTransport.ReceivedAt)
                .Set(x => x.VerifiedBy, updatedTransport.VerifiedBy)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            await _transportCollection.UpdateOneAsync(filter, update);
        }

        public async Task ReceiveAsync(
            string transportId,
            string sealPhotoAtFactory,
            bool sealVerified,
            bool received,
            string? batchNumber,
            DateTime? receivedAt,
            string? verifiedBy)
        {
            var filter = BuildTransportIdentifierFilter(transportId);

            var update = Builders<Transport>.Update
                .Set(x => x.SealPhotoAtFactory, sealPhotoAtFactory)
                .Set(x => x.SealVerified, sealVerified)
                .Set(x => x.Received, received)
                .Set(x => x.BatchNumber, batchNumber)
                .Set(x => x.ReceivedAt, receivedAt)
                .Set(x => x.VerifiedBy, verifiedBy)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            await _transportCollection.UpdateOneAsync(filter, update);
        }

        public async Task RemoveAsync(string transportId)
        {
            var filter = BuildTransportIdentifierFilter(transportId);
            await _transportCollection.DeleteOneAsync(filter);
        }
    }
}
