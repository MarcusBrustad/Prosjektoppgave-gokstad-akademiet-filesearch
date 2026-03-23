using Elastic.Clients.Elasticsearch;
using FileSearch.Api.Extensions;
using FileSearch.Api.Middleware;
using Serilog;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.AddSerilog();
builder.Services.AddScoped<RequestLoggingMiddleware>();

builder.Services.AddProblemDetails();

var settings = new ElasticsearchClientSettings(new Uri("http://localhost:9200"));
builder.Services.AddSingleton(new ElasticsearchClient(settings));

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
