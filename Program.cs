using backend.Data;
using backend.Models.Dto;
using backend.Options;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.OpenApi.Models;

const string FrontendCorsPolicy = "FrontendPolicy";
const int CacheSizeLimit = 64;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("ClientId", new OpenApiSecurityScheme
    {
        Name = "X-Client-Id",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "Anonymous client identifier (GUID), e.g. 11111111-1111-1111-1111-111111111111"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ClientId" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddOptions<CarbonIntensityOptions>()
    .BindConfiguration(CarbonIntensityOptions.Section).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<OpenChargeMapOptions>()
    .BindConfiguration(OpenChargeMapOptions.Section).ValidateDataAnnotations().ValidateOnStart();

var carbon = builder.Configuration.GetSection(CarbonIntensityOptions.Section).Get<CarbonIntensityOptions>()!;
var openChargeMap = builder.Configuration.GetSection(OpenChargeMapOptions.Section).Get<OpenChargeMapOptions>()!;

builder.Services.AddHttpClient<CarbonIntensityClient>(http =>
{
    http.BaseAddress = new Uri(carbon.BaseUrl.TrimEnd('/') + "/");
    http.Timeout = TimeSpan.FromSeconds(carbon.TimeoutSeconds);
});

builder.Services.AddHttpClient<IOpenChargeMapClient, OpenChargeMapClient>(http =>
{
    http.BaseAddress = new Uri(openChargeMap.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(openChargeMap.TimeoutSeconds);
    http.DefaultRequestHeaders.Add("X-API-Key", openChargeMap.ApiKey);
    http.DefaultRequestHeaders.Add("User-Agent", "LondonEVChargingApp/1.0");
});

builder.Services.AddMemoryCache(o => o.SizeLimit = CacheSizeLimit);
builder.Services.AddScoped<ICarbonIntensityClient>(sp => new CachedCarbonIntensityClient(
    sp.GetRequiredService<CarbonIntensityClient>(),
    sp.GetRequiredService<IMemoryCache>(),
    TimeSpan.FromMinutes(carbon.CacheMinutes)));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<GenerationMixService>();
builder.Services.AddScoped<ChargingWindowService>();
builder.Services.AddScoped<ChargerService>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<ChargerImportService>();

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
        new ErrorResponse(
            ErrorCodes.InvalidRequest,
            $"Invalid value for: {string.Join(", ", context.ModelState.Keys)}.")));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .WithHeaders("Content-Type", "X-Client-Id")
        .WithMethods("GET", "POST", "DELETE")));

var app = builder.Build();

app.UseExceptionHandler();

await PrepareDatabaseAsync(app);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(FrontendCorsPolicy);
app.UseHttpsRedirection();
app.MapControllers();

app.Run();

static async Task PrepareDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (!await db.Chargers.AnyAsync())
        await scope.ServiceProvider.GetRequiredService<ChargerImportService>().ImportAsync();
}