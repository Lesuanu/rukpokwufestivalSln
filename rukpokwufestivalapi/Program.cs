using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.Runtime;
using API.Endpoints;
using Application.Features.Authentication;
using Application.Features.Authentication.PromoteOrganizer;
using Application.Organizer.Requests;
using Domain.Entities;
using FluentValidation;
using Infrastructure.Authentication;
using Infrastructure.DynamoDb.Repositories;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using rukpokwufestivalapi.Domain.Authentication;
using rukpokwufestivalapi.Domain.Repositories;
using rukpokwufestivalapi.Features.Authentication;
using rukpokwufestivalapi.Features.Authentication.Register;
using rukpokwufestivalapi.Features.Contestants;
using rukpokwufestivalapi.Features.FestivalEvents;
using rukpokwufestivalapi.Features.FestivalEvents.CreateFestivalEvent;
using rukpokwufestivalapi.Features.FestivalEvents.DeleteFestivalEvent;
using rukpokwufestivalapi.Features.FestivalEvents.GetFestivalEvent;
using rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;
using rukpokwufestivalapi.Features.Festivals;
using rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent;
using rukpokwufestivalapi.Features.Festivals.GetFestivalEvent;
using rukpokwufestivalapi.Features.LineUp;
using rukpokwufestivalapi.Features.NewsLetter;
using rukpokwufestivalapi.Features.Organizer;
using rukpokwufestivalapi.Features.PageantEditions;
using rukpokwufestivalapi.Features.Pageants;
using rukpokwufestivalapi.Features.Pageants.DeleteApplication;
using rukpokwufestivalapi.Features.Pageants.GetApplications;
using rukpokwufestivalapi.Features.Pageants.PostApplication;
using rukpokwufestivalapi.Features.Pageants.UpdateApplication;
using rukpokwufestivalapi.Features.Pageants.VoteContestant;
using rukpokwufestivalapi.Features.Services;
using rukpokwufestivalapi.Features.Tickets;
using rukpokwufestivalapi.Features.Vendors;
using rukpokwufestivalapi.Features.Vendors.VendorsOrder;
using rukpokwufestivalapi.Infrastructure.Authentication;
using rukpokwufestivalapi.Infrastructure.Email;
using Stripe;
using System.Runtime.Intrinsics.X86;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

Console.WriteLine("=== CONFIGURATION DEBUG ===");
Console.WriteLine($"AWS:AccessKey = {builder.Configuration["AWS:AccessKey"]}");
Console.WriteLine($"AWS:SecretKey = {builder.Configuration["AWS:SecretKey"]}");
Console.WriteLine($"AWS:Region = {builder.Configuration["AWS:Region"]}");
Console.WriteLine("============================");

// ✅ Load and validate JWT configuration
// Define your JWT Settings section name
var jwtSettings = builder.Configuration.GetSection("JwtSettings");

// FORCE a direct string key value right here - ignoring appsettings and launchSettings completely
string secret = "A_Secure_Secret_Key_That_Is_At_Least_32_Characters_Long!";

// The rest of your fallback check can remain or be skipped since 'secret' is explicitly defined above
if (string.IsNullOrEmpty(secret) || secret.Length < 32)
{
    secret = "A_Secure_Secret_Key_That_Is_At_Least_32_Characters_Long!";
}

Console.WriteLine($"✅ JWT Secret configured. Length: {secret.Length}");

Console.WriteLine($"✅ JWT Secret configured. Length: {secret.Length}");

// ✅ Create the JWT settings object
var jwtSettingsObj = new JwtSettings
{
    Secret = secret,
    Issuer = jwtSettings["Issuer"] ?? "FestivalApp",
    Audience = jwtSettings["Audience"] ?? "FestivalAppUsers",
    ExpiryMinutes = int.TryParse(jwtSettings["ExpiryMinutes"], out var expiry) ? expiry : 60
};

// ✅ Register JWT settings as a singleton
builder.Services.AddSingleton(jwtSettingsObj);

var awsAccessKey = builder.Configuration["AWS:AccessKey"];
var awsSecretKey = builder.Configuration["AWS:SecretKey"];
var awsRegion = builder.Configuration["AWS:Region"] ?? "us-east-1";
// ✅ VALIDATE CREDENTIALS ARE PRESENT
if (string.IsNullOrEmpty(awsAccessKey) || string.IsNullOrEmpty(awsSecretKey))
{
    Console.WriteLine("⚠️ WARNING: AWS credentials not found in appsettings.json!");
    Console.WriteLine("Please ensure AWS:AccessKey and AWS:SecretKey are set.");
}

var credentials = new BasicAWSCredentials(awsAccessKey, awsSecretKey);
var dynamoDbConfig = new AmazonDynamoDBConfig
{
    RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(awsRegion),
    UseHttp = false,  // Use HTTPS
    // For development only - add retry policy
    MaxErrorRetry = 3
}; 

//builder.Services.AddSingleton<IAmazonDynamoDB>(new AmazonDynamoDBClient(credentials, dynamoDbConfig));
// 1. Configure AWS/DynamoDB
var awsOptions = builder.Configuration.GetAWSOptions();
var serviceUrl = builder.Configuration["DynamoDb:ServiceUrl"];

if (!string.IsNullOrEmpty(serviceUrl))
{
    builder.Services.AddSingleton<IAmazonDynamoDB>(_ =>
        new AmazonDynamoDBClient(
            new BasicAWSCredentials("local", "local"),
            new AmazonDynamoDBConfig
            {
                ServiceURL = serviceUrl,
                AuthenticationRegion = "us-east-1"
            }));
}
else
{
    builder.Services.AddAWSService<IAmazonDynamoDB>();
}
Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");
Console.WriteLine($"DynamoDB endpoint: {(string.IsNullOrEmpty(serviceUrl) ? "REAL AWS" : serviceUrl)}");
builder.Services.AddSingleton<IDynamoDBContext>(sp =>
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
//builder.WebHost.UseUrls("http://localhost:5000", "https://localhost:5001");
builder.Services.AddIdentityWithDynamoDb(awsOptions);
builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);

// 3. Configure JWT
//var jwtSettings = builder.Configuration.GetSection("JwtSettings");
//var secret = jwtSettings["Secret"] ?? throw new InvalidOperationException("JWT Secret not configured");
var key = Encoding.ASCII.GetBytes(secret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["JwtSettings:Issuer"] ?? "FestivalApp",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["JwtSettings:Audience"] ?? "FestivalAppUsers",
        ValidateLifetime = true,
        //ClockSkew = TimeSpan.Zero
        ClockSkew = TimeSpan.FromMinutes(5)
    };
});

// 4. Add Authorization
builder.Services.AddAuthorization();
// 5. Register your custom services
builder.Services.AddAWSService<Amazon.S3.IAmazonS3>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRegisterHandler, RegisterHandler>();
// Register CreateFestivalEvent validator and handler so endpoints can resolve them from DI
builder.Services.AddScoped<CreateFestivalEventValidator>();
builder.Services.AddScoped<CreateFestivalEventHandler>();
// Register GetFestivalEvent validator and handler
builder.Services.AddScoped<GetFestivalEventValidator>();
builder.Services.AddScoped<GetFestivalEventHandler>();
// Register pageant validator and handler
builder.Services.AddScoped<IValidator<SubmitPageantRequest>, SubmitPageantValidator>();
builder.Services.AddScoped<IValidator<UpdatePageantApplicationRequest>, UpdatePageantApplicationValidator>();
builder.Services.AddScoped<SubmitPageantHandler>();
builder.Services.AddScoped<SubmitPageantHandler>();
builder.Services.AddScoped<GetPageantApplicationsHandler>();
builder.Services.AddScoped<UpdatePageantApplicationHandler>();
builder.Services.AddScoped<DeletePageantApplicationHandler>();
builder.Services.AddScoped<PageantEditionHandler>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<VoteContestantHandler>();
builder.Services.AddScoped<IValidator<VoteContestantRequest>, VoteContestantValidator>();
builder.Services.AddScoped<PromoteOrganizerHandler>();
builder.Services.AddScoped<IValidator<PromoteOrganizerRequest>, PromoteOrganizerValidator>();
builder.Services.AddHttpClient<IEmailService, BrevoEmailService>();
builder.Services.AddScoped<GetOrganizerOverviewHandler>();
builder.Services.AddScoped<UpdateApplicationStatusHandler>();
builder.Services.AddScoped<DeleteApplicationHandler>();
builder.Services.AddScoped<ManageUserRolesHandler>();
builder.Services.AddScoped<IValidator<ManageUserRolesRequest>, ManageUserRolesValidator>();
builder.Services.AddScoped<IValidator<UpdateApplicationStatusRequest>, UpdateApplicationStatusValidator>();
builder.Services.AddScoped<IValidator<CreateEventRequest>, CreateEventValidator>();
builder.Services.AddScoped<IValidator<UpdateEventRequest>, UpdateEventValidator>();
builder.Services.AddScoped<CreateFestivalEventHandlers>();
builder.Services.AddScoped<DeleteFestivalEventHandlers>();
builder.Services.AddScoped<UpdateFestivalEventHandlers>();
builder.Services.AddScoped<GetFestivalEventHandlers>();
builder.Services.AddScoped<SeedEventHandler>();
builder.Services.AddScoped<TicketTierHandlers>();
builder.Services.AddScoped<TicketOrderHandlers>();
builder.Services.AddScoped<IValidator<UpsertTicketTierRequest>, UpsertTicketTierValidator>();
builder.Services.AddScoped<IValidator<CreateTicketOrderRequest>, CreateTicketOrderValidator>();
builder.Services.AddScoped<SubscribeNewsletterHandler>();
builder.Services.AddScoped<NewsletterBroadcastHandler>();
builder.Services.AddScoped<LineupHandlers>();
builder.Services.AddScoped<IValidator<SubmitLineupApplicationRequest>, SubmitLineupApplicationValidator>();
builder.Services.AddScoped<VendorHandlers>();
builder.Services.AddScoped<VendorOrderHandlers>();
builder.Services.AddScoped<IValidator<SubmitVendorApplicationRequest>, SubmitVendorApplicationValidator>();


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFirebase",
        policy =>
        {
            policy.WithOrigins(
                        "http://localhost:4200",
                        "https://localhost:4200",
                        "https://fir-demo-3fbee.web.app",
                        "https://fir-demo-3fbee.firebaseapp.com",
                        "https://rufest.org",
                        "https://web.app",
                        "https://www.rufest.org"
                    ) 
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Festival API",
        Version = "v1",
        Description = "API for Festival Management System"
    });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});


var app = builder.Build();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Festival API v1");
    });

}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("AllowFirebase");
app.UseAuthentication();
app.UseAuthorization();

app.MapFestivalEndpoints();
app.MapAuthEndpoints();
app.MapPageantEndpoints();
app.MapPageantEditionEndpoints();
app.MapOrganizerEndpoints();
app.MapEventEndpoints();
app.MapTicketEndpoints();
app.MapLineupEndpoints();
app.MapVendorEndpoints();
app.MapVendorOrderEndpoints();
app.MapPost("/api/newsletter/subscribe", async (
    SubscribeRequest request,
    SubscribeNewsletterHandler handler) =>
{
    try
    {
        var result = await handler.HandleAsync(request);
        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
});

app.Run();
