using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using Xunit;
using rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent;
using Amazon.DynamoDBv2.DocumentModel;
using System.Diagnostics.CodeAnalysis;
using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.test.Integration
{
    public class CreateFestivalEventTests
        : IClassFixture<rukpokwufestivalapi.test.Shared.CustomIntegrationWebApplicationFactory<Program>>
    {
        private readonly rukpokwufestivalapi.test.Shared.CustomIntegrationWebApplicationFactory<Program> _factory;

        public CreateFestivalEventTests(rukpokwufestivalapi.test.Shared.CustomIntegrationWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Post_CreateFestivalEvent_ReturnsCreatedAndId()
        {
            // Arrange: replace the CreateFestivalEventHandler with a test double that doesn't call DynamoDB
            var client = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove any existing registration for CreateFestivalEventHandler
                    var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(CreateFestivalEventHandler));
                    if (descriptor != null) services.Remove(descriptor);

                    // Register test handler
                    services.AddScoped<CreateFestivalEventHandler>(_ => new TestCreateFestivalEventHandler());
                });
            }).CreateClient();

            var request = new CreateFestivalEventRequest
            {
                Day = 1,
                Title = "Test Event",
                Category = "Music",
                Date = "2026-10-10",
                Time = "18:00",
                Location = "Main Stage",
                Description = "A test event",
                Image = "https://example.com/image.jpg"
            };

            // Act
            var response = await client.PostAsJsonAsync("/festivals/events", request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var content = await response.Content.ReadFromJsonAsync<CreateFestivalEventResponse>();
            Assert.NotNull(content);
            Assert.True(content.Success);
            Assert.True(content.Id > 0);
        }

        private class TestCreateFestivalEventHandler : CreateFestivalEventHandler
        {
            public TestCreateFestivalEventHandler() : base(new FakeDynamoDbContext()) { }

            public override async Task<CreateFestivalEventResponse> HandleAsync(CreateFestivalEventRequest request)
            {
                // Return a deterministic id for testing
                await Task.CompletedTask;
                return new CreateFestivalEventResponse { Success = true, Message = "Test created", Id = 12345 };
            }
        }

        // Minimal fake context used to satisfy base constructor; methods are no-op
        private class FakeDynamoDbContext : Amazon.DynamoDBv2.DataModel.IDynamoDBContext
        {
            public void Dispose() { }

            // Implement only the SaveAsync overloads used by the production handler
            public Task SaveAsync<T>(T value, CancellationToken cancellationToken = default)
            {
                return Task.CompletedTask;
            }

            // The interface has many members; provide no-op / throw implementations for all others
            #region NotImplementedMembers
            public T FromDocument<T>(Amazon.DynamoDBv2.DocumentModel.Document document) => throw new System.NotImplementedException();
            public Task<T> LoadAsync<T>(object hashKey, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<T> LoadAsync<T>(object hashKey, Amazon.DynamoDBv2.DocumentModel.Document document, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<T> LoadAsync<T>(object hashKey, object rangeKey, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<T> LoadAsync<T>(object hashKey, object rangeKey, Amazon.DynamoDBv2.DocumentModel.Document document, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<T> LoadAsync<T>(Amazon.DynamoDBv2.DocumentModel.Document document, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task DeleteAsync<T>(T value, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task DeleteAsync<T>(object hashKey, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task DeleteAsync<T>(object hashKey, object rangeKey, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<List<T>> ExecuteAsync<T>(Amazon.DynamoDBv2.DocumentModel.ScanOperationConfig operationConfig) => throw new System.NotImplementedException();
            public Amazon.DynamoDBv2.DocumentModel.Document ToDocument<T>(T value) => throw new System.NotImplementedException();
            public Task SaveAsync<T>(T value, Amazon.DynamoDBv2.DataModel.DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task SaveAsync<T>(T value, Amazon.DynamoDBv2.DocumentModel.Document document, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<T> FromDocumentAsync<T>(Amazon.DynamoDBv2.DocumentModel.Document document) => throw new System.NotImplementedException();
            public Task<IEnumerable<T>> FromDocumentsAsync<T>(IEnumerable<Amazon.DynamoDBv2.DocumentModel.Document> documents) => throw new System.NotImplementedException();
            public Task<T> GetTargetAsync<T>(object hashKey, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<T> GetTargetAsync<T>(object hashKey, object rangeKey, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<T> GetTargetAsync<T>(Amazon.DynamoDBv2.DocumentModel.Document document, CancellationToken cancellationToken = default) => throw new System.NotImplementedException();
            public Task<IEnumerable<T>> FromDocumentsAsync<T>(IEnumerable<Amazon.DynamoDBv2.DocumentModel.Document> documents, CancellationToken cancellationToken) => throw new System.NotImplementedException();
            public Task<List<T>> ExecuteAsync<T>(Amazon.DynamoDBv2.DocumentModel.QueryOperationConfig operationConfig) => throw new System.NotImplementedException();
            public Task<List<T>> ExecuteAsync<T>(Amazon.DynamoDBv2.DocumentModel.ScanOperationConfig operationConfig, CancellationToken cancellationToken) => throw new System.NotImplementedException();
            public Task<object> ExecuteExpressionAsync(Amazon.DynamoDBv2.DocumentModel.Document expression) => throw new System.NotImplementedException();

            public void RegisterTableDefinition(Table table)
            {
                throw new NotImplementedException();
            }

            public Document ToDocument<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T value, DynamoDBOperationConfig operationConfig)
            {
                throw new NotImplementedException();
            }

            public Document ToDocument<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T value, ToDocumentConfig toDocumentConfig)
            {
                throw new NotImplementedException();
            }

            public T FromDocument<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(Document document, DynamoDBOperationConfig operationConfig)
            {
                throw new NotImplementedException();
            }

            public T FromDocument<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(Document document, FromDocumentConfig fromDocumentConfig)
            {
                throw new NotImplementedException();
            }

            public IEnumerable<T> FromDocuments<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(IEnumerable<Document> documents)
            {
                throw new NotImplementedException();
            }

            public IEnumerable<T> FromDocuments<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(IEnumerable<Document> documents, DynamoDBOperationConfig operationConfig)
            {
                throw new NotImplementedException();
            }

            public IEnumerable<T> FromDocuments<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(IEnumerable<Document> documents, FromDocumentConfig fromDocumentConfig)
            {
                throw new NotImplementedException();
            }

            public IBatchGet<T> CreateBatchGet<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>()
            {
                throw new NotImplementedException();
            }

            public IBatchGet<T> CreateBatchGet<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IBatchGet<T> CreateBatchGet<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(BatchGetConfig batchGetConfig)
            {
                throw new NotImplementedException();
            }

            public IMultiTableBatchGet CreateMultiTableBatchGet(params IBatchGet[] batches)
            {
                throw new NotImplementedException();
            }

            public IBatchWrite<T> CreateBatchWrite<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>()
            {
                throw new NotImplementedException();
            }

            public IBatchWrite<T> CreateBatchWrite<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IBatchWrite<object> CreateBatchWrite([DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] Type valuesType)
            {
                throw new NotImplementedException();
            }

            public IBatchWrite<object> CreateBatchWrite([DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] Type valuesType, DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IBatchWrite<T> CreateBatchWrite<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(BatchWriteConfig batchWriteConfig)
            {
                throw new NotImplementedException();
            }

            public IBatchWrite<object> CreateBatchWrite([DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] Type valuesType, BatchWriteConfig batchWriteConfig)
            {
                throw new NotImplementedException();
            }

            public IMultiTableBatchWrite CreateMultiTableBatchWrite(params IBatchWrite[] batches)
            {
                throw new NotImplementedException();
            }

            public ITransactGet<T> CreateTransactGet<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>()
            {
                throw new NotImplementedException();
            }

            public ITransactGet<T> CreateTransactGet<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public ITransactGet<T> CreateTransactGet<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(TransactGetConfig transactGetConfig)
            {
                throw new NotImplementedException();
            }

            public IMultiTableTransactGet CreateMultiTableTransactGet(params ITransactGet[] transactionParts)
            {
                throw new NotImplementedException();
            }

            public ITransactWrite<T> CreateTransactWrite<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>()
            {
                throw new NotImplementedException();
            }

            public ITransactWrite<T> CreateTransactWrite<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public ITransactWrite<T> CreateTransactWrite<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(TransactWriteConfig transactWriteConfig)
            {
                throw new NotImplementedException();
            }

            public IMultiTableTransactWrite CreateMultiTableTransactWrite(params ITransactWrite[] transactionParts)
            {
                throw new NotImplementedException();
            }

            public Task SaveAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T value, SaveConfig saveConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task SaveAsync([DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] Type valueType, object value, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task SaveAsync([DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] Type valueType, object value, DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task SaveAsync([DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] Type valueType, object value, SaveConfig saveConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<T> LoadAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<T> LoadAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, LoadConfig loadConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<T> LoadAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, object rangeKey, DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<T> LoadAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, object rangeKey, LoadConfig loadConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<T> LoadAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T keyObject, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<T> LoadAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T keyObject, DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task<T> LoadAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T keyObject, LoadConfig loadConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task DeleteAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T value, DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task DeleteAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(T value, DeleteConfig deleteConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task DeleteAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task DeleteAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, DeleteConfig deleteConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task DeleteAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, object rangeKey, DynamoDBOperationConfig operationConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task DeleteAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKey, object rangeKey, DeleteConfig deleteConfig, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task ExecuteBatchGetAsync(params IBatchGet[] batches)
            {
                throw new NotImplementedException();
            }

            public Task ExecuteBatchGetAsync(IBatchGet[] batches, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task ExecuteBatchWriteAsync(IBatchWrite[] batches, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task ExecuteTransactGetAsync(ITransactGet[] transactionParts, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public Task ExecuteTransactWriteAsync(ITransactWrite[] transactionParts, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> ScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(IEnumerable<ScanCondition> conditions)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> ScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(ContextExpression filterExpression)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> ScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(IEnumerable<ScanCondition> conditions, DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> ScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(IEnumerable<ScanCondition> conditions, ScanConfig scanConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> ScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(ContextExpression filterExpression, ScanConfig scanConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> FromScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(ScanOperationConfig scanConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> FromScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(ScanOperationConfig scanConfig, DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> FromScanAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(ScanOperationConfig scanConfig, FromScanConfig fromScanConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> QueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKeyValue)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> QueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKeyValue, DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> QueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKeyValue, QueryConfig queryConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> QueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKeyValue, QueryOperator op, IEnumerable<object> values)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> QueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKeyValue, QueryOperator op, IEnumerable<object> values, DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> QueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(object hashKeyValue, QueryOperator op, IEnumerable<object> values, QueryConfig queryConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> QueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(QueryConditional queryConditional, QueryConfig queryConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> FromQueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(QueryOperationConfig queryConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> FromQueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(QueryOperationConfig queryConfig, DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> FromQueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(QueryOperationConfig queryConfig, FromQueryConfig fromQueryConfig)
            {
                throw new NotImplementedException();
            }

            public IAsyncSearch<T> FromQueryAsync<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(QueryDocumentOperationRequest queryOperationRequest, FromQueryConfig fromQueryConfig)
            {
                throw new NotImplementedException();
            }

            public ITable GetTargetTable<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>()
            {
                throw new NotImplementedException();
            }

            public ITable GetTargetTable<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(DynamoDBOperationConfig operationConfig = null)
            {
                throw new NotImplementedException();
            }

            public ITable GetTargetTable<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(GetTargetTableConfig getTargetTableConfig)
            {
                throw new NotImplementedException();
            }
            #endregion
        }
    }
}
