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
builder.Services.AddScoped<GenerationMixService>();
builder.Services.AddScoped<ChargingWindowService>();
builder.Services.AddScoped<ChargerService>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins("http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));



var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors();

app.MapControllers();

app.Run();