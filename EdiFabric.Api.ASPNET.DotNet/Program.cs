using EdiFabric.Api.DotNet;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

var serial = app.Configuration["ApiKey"];
if (string.IsNullOrEmpty(serial))
    throw new Exception("No ApiKey configuration in appsettings.json.");

//  The template class libraries in the templates folder, if there are any, then the template packages, and the license.
var templates = app.Configuration["TemplatesPath"];
EdiServices.Init(serial, string.IsNullOrWhiteSpace(templates) ? Path.Combine(AppContext.BaseDirectory, "templates") : templates);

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
