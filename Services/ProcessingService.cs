using FarmAPI.Models;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace FarmAPI.Services
{
    public class ProcessingService
    {
        private readonly IMongoCollection<Processing> _processingCollection;
        private static int _indexesInitialized;

        public ProcessingService(IDatabaseFactory db, IOptions<FarmGrowDatabaseSettings> settings)
        {
            var collectionName = string.IsNullOrWhiteSpace(settings.Value.ProcessingCollectionName)
                ? "Processing"
                : settings.Value.ProcessingCollectionName;
            _processingCollection = db.FarmGrow.GetCollection<Processing>(collectionName);
            EnsureIndexes();
        }

        private void EnsureIndexes()
        {
            if (Interlocked.Exchange(ref _indexesInitialized, 1) == 1)
            {
                return;
            }

            try
            {
                // Upgrade legacy non-unique batchNumber index if present
                try
                {
                    var existingIndexes = _processingCollection.Indexes.List().ToList();
                    var hasLegacyBatchIndex = existingIndexes.Any(idx =>
                        idx.Contains("name") && idx["name"].AsString == "ix_processing_batchNumber");
                    if (hasLegacyBatchIndex)
                    {
                        _processingCollection.Indexes.DropOne("ix_processing_batchNumber");
                    }
                }
                catch (Exception dropEx)
                {
                    Console.WriteLine($"[ProcessingService] Warning: could not drop legacy batch index: {dropEx.Message}");
                }

                var processingIdIndex = new CreateIndexModel<Processing>(
                    Builders<Processing>.IndexKeys.Ascending(x => x.ProcessingId),
                    new CreateIndexOptions
                    {
                        Name = "ux_processing_processingId",
                        Unique = true
                    });

                var batchIndex = new CreateIndexModel<Processing>(
                    Builders<Processing>.IndexKeys.Ascending(x => x.BatchNumber),
                    new CreateIndexOptions
                    {
                        Name = "ux_processing_batchNumber",
                        Unique = true
                    });

                _processingCollection.Indexes.CreateMany(new[] { processingIdIndex, batchIndex });
            }
            catch (Exception ex)
            {
                Interlocked.Exchange(ref _indexesInitialized, 0);
                Console.WriteLine($"[ProcessingService] Warning: could not ensure indexes: {ex.Message}");
            }
        }

        private FilterDefinition<Processing> BuildIdentifierFilter(string processingId)
        {
            if (ObjectId.TryParse(processingId, out _))
            {
                return Builders<Processing>.Filter.Or(
                    Builders<Processing>.Filter.Eq(x => x.ProcessingId, processingId),
                    Builders<Processing>.Filter.Eq(x => x.Id, processingId)
                );
            }

            return Builders<Processing>.Filter.Eq(x => x.ProcessingId, processingId);
        }

        public async Task<List<Processing>> GetAsync(string? status = null)
        {
            var filter = string.IsNullOrWhiteSpace(status)
                ? Builders<Processing>.Filter.Empty
                : Builders<Processing>.Filter.Eq(x => x.Status, status);

            return await _processingCollection
                .Find(filter)
                .SortByDescending(x => x.ProcessingDate)
                .ThenByDescending(x => x.StartDateTime)
                .ToListAsync();
        }

        public async Task<Processing?> GetByProcessingIdAsync(string processingId)
        {
            var filter = BuildIdentifierFilter(processingId);
            return await _processingCollection.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<List<Processing>> GetByBatchNumberAsync(string batchNumber) =>
            await _processingCollection
                .Find(x => x.BatchNumber == batchNumber)
                .SortByDescending(x => x.ProcessingDate)
                .ToListAsync();

        public async Task CreateAsync(Processing newProcessing) =>
            await _processingCollection.InsertOneAsync(newProcessing);

        public async Task UpdateAsync(string processingId, Processing updated)
        {
            var filter = BuildIdentifierFilter(processingId);

            // BatchNumber intentionally stays intact with the processing record
            var update = Builders<Processing>.Update
                .Set(x => x.ProcessingDate, updated.ProcessingDate)
                .Set(x => x.StartDateTime, updated.StartDateTime)
                .Set(x => x.FinishDateTime, updated.FinishDateTime)
                .Set(x => x.StartWeight, updated.StartWeight)
                .Set(x => x.EndWeight, updated.EndWeight)
                .Set(x => x.Status, updated.Status)
                .Set(x => x.CurcuminTestCertificateUrl, updated.CurcuminTestCertificateUrl)
                .Set(x => x.UpdatedBy, updated.UpdatedBy)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            await _processingCollection.UpdateOneAsync(filter, update);
        }

        public async Task UpdateStatusAsync(
            string processingId,
            string status,
            DateTime? finishDateTime,
            double? endWeight,
            string? curcuminTestCertificateUrl,
            string? updatedBy)
        {
            var filter = BuildIdentifierFilter(processingId);

            var update = Builders<Processing>.Update
                .Set(x => x.Status, status)
                .Set(x => x.FinishDateTime, finishDateTime)
                .Set(x => x.EndWeight, endWeight)
                .Set(x => x.CurcuminTestCertificateUrl, curcuminTestCertificateUrl)
                .Set(x => x.UpdatedBy, updatedBy)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            await _processingCollection.UpdateOneAsync(filter, update);
        }

        public async Task RemoveAsync(string processingId)
        {
            var filter = BuildIdentifierFilter(processingId);
            await _processingCollection.DeleteOneAsync(filter);
        }
    }
}
