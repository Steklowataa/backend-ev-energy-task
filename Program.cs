using backend.Services;
using backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("ClientId", new OpenApiSecurityScheme
    {
        Name = "X-Client-Id",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "Anonimowy identyfikator klienta (GUID), np. 11111111-1111-1111-1111-111111111111"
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
builder.Services.AddHttpClient<ICarbonIntensityClient, CarbonIntensityClient>();
builder.Services.AddHttpClient<IOpenChargeMapClient, OpenChargeMapClient>(
    (sp, client) =>
    {
        var config = sp.GetRequiredService<IConfiguration>();

        client.BaseAddress = new Uri(
            config["OpenChargeMap:BaseUrl"]!);

        var apiKey = config["OpenChargeMap:ApiKey"];

        client.DefaultRequestHeaders.Add("X-API-Key", apiKey);

        client.DefaultRequestHeaders.Add(
            "User-Agent",
            "LondonEVChargingApp/1.0");
    });
builder.Services.AddScoped<GenerationMixService>();
builder.Services.AddScoped<ChargerImportService>();
builder.Services.AddScoped<ChargingWindowService>();
builder.Services.AddScoped<ChargerService>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins("https://frontend-ev-energy-task.onrender.com")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});



var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<AppDbContext>();
    var httpClient = new HttpClient();
    var apiKey = builder.Configuration["OpenChargeMap:ApiKey"] ?? "";

    await DbSeeder.SeedChargersAsync(context, httpClient, apiKey);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.UseCors("FrontendPolicy");
app.UseHttpsRedirection();

app.MapControllers();

app.Run();