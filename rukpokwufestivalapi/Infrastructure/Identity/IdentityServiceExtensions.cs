// Infrastructure/Identity/IdentityServiceExtensions.cs
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.Extensions.NETCore.Setup;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;


namespace Infrastructure.Identity
{
    public static class IdentityServiceExtensions
    {
        public static IServiceCollection AddIdentityWithDynamoDb(
            this IServiceCollection services,
            AWSOptions awsOptions)
        {
            // Add AWS DynamoDB client
            services.AddDefaultAWSOptions(awsOptions);
            //services.AddAWSService<IAmazonDynamoDB>();

            // Add Identity with DynamoDB stores
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // Password settings
                options.Password.RequireDigit = false;
                options.Password.RequiredLength = 4;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;

                // Lockout settings
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;

                // User settings
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddDefaultTokenProviders()
            // This is the key - use DynamoDB as the store
            .AddRoles<IdentityRole>();

            // ✅ Register custom stores
            services.AddScoped<IUserStore<ApplicationUser>, DynamoDbUserStore>();
            services.AddScoped<IRoleStore<IdentityRole>, DynamoDbRoleStore>();

            services.AddScoped<UserManager<ApplicationUser>>();
            services.AddScoped<SignInManager<ApplicationUser>>();
            services.AddScoped<RoleManager<IdentityRole>>();

            return services;
        }
    }
}