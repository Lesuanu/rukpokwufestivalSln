// Infrastructure/DynamoDb/Configuration/DynamoDbServiceExtensions.cs
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.DynamoDb.Configuration
{
    public static class DynamoDbServiceExtensions
    {
        public static IServiceCollection ConfigureDynamoDb(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var config = configuration.GetSection("DynamoDb").Get<DynamoDbSettings>()
                ?? new DynamoDbSettings();

            // Register DynamoDBContext as a singleton
            services.AddSingleton<IDynamoDBContext>(sp =>
            {
                var client = sp.GetRequiredService<IAmazonDynamoDB>();

                return new DynamoDBContextBuilder()
                    .WithDynamoDBClient(() => client)
                    .ConfigureContext(config =>
                    {
                        //config.TableNamePrefix = "FestivalApp_";
                        config.SkipVersionCheck = true;
                        config.Conversion = DynamoDBEntryConversion.V2;
                        config.ConsistentRead = false;
                        config.IgnoreNullValues = true;
                    })
                    .Build();
            });

            return services;
        }
    }

    public class DynamoDbSettings
    {
        public string TablePrefix { get; set; } = "FestivalApp_";
        public string? ServiceURL { get; set; }
        public bool UseLocal { get; set; }
    }
}