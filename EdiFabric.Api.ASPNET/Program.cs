using EdiFabric.Api.ASPNET;
using EdiFabric.Native.X12;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<ILocalModelsService, LocalModelsService>();

var app = builder.Build();

var serial = app.Configuration["ApiKey"];
if (string.IsNullOrEmpty(serial))
    throw new Exception("No ApiKey configuration in appsettings.json.");

var libraryPath = app.Configuration["LibraryPath"];
EdiFabricX12.Load(string.IsNullOrWhiteSpace(libraryPath) ? null : libraryPath);

//  Local models in map/map.json, if there are any, then the license and model map of the configured serial.
var localModels = app.Services.GetRequiredService<ILocalModelsService>();
localModels.Init(Path.Combine(app.Environment.ContentRootPath, "map", "map.json"));
SerialGate.Init(localModels, serial);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options =>
    {
        options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
    });
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
