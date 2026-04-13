using FileSearch.Api.Extensions;
using FileSearch.Api.Middleware;
using FileSearch.Core.DependencyInjection;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.AddSerilog();
builder.Services.AddCoreServices(builder.Configuration);
builder.Services.AddElasticsearch(builder.Configuration);
builder.Services.AddS3(builder.Configuration);

builder.Services.AddProblemDetails();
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
