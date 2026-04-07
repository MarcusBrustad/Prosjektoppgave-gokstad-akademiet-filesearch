using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using FileSearch.Api.DataBase;
using Elastic.Clients.Elasticsearch;
using FileSearch.Api.Extensions;
using FileSearch.Api.Middleware;
using Microsoft.EntityFrameworkCore;
using FileSearch.Api.Repository;
using FileSearch.Api.Repository.Interfaces;
using FileSearch.Api.Services;
using Serilog;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.AddSerilog();
builder.Services.AddScoped<RequestLoggingMiddleware>();
builder.Services.AddScoped<IHashedContentRepository, HashedContentRepository>();
builder.Services.AddScoped<IFileRepository, ElasticsearchFileRepository>();
builder.Services.AddScoped<ITitleRepository, TitleRepository>();
builder.Services.AddScoped<IFilesearchService, FilesearchService>();
builder.Services.AddScoped<IFileProcessingService, FileProcessingService>();

builder.Services.AddProblemDetails();

var url = builder.Configuration["Elasticsearch:Url"] ??
          throw new InvalidOperationException("Elasticsearch:Url is not configured");
var indexName = builder.Configuration["Elasticsearch:Indices:Files"] ??
                throw new InvalidOperationException("Elasticsearch:Indices:Files is not configured");
var settings = new ElasticsearchClientSettings(new Uri(url)).DefaultIndex(indexName);
builder.Services.AddSingleton(new ElasticsearchClient(settings));

var region = builder.Configuration["S3:Region"] ??
             throw new InvalidOperationException("S3 region is not configured");
var bucketName = builder.Configuration["S3:BucketName"] ??
                 throw new InvalidOperationException("S3 bucket name is not configured");
var accessKey = builder.Configuration["S3:AccessKey"] ??
                throw new InvalidOperationException("S3 access key is not configured");
var secretKey = builder.Configuration["S3:SecretKey"] ??
                throw new InvalidOperationException("S3 secret key is not configured");
var credentials = new BasicAWSCredentials(accessKey, secretKey);
builder.Services.AddSingleton(new AmazonS3Client(credentials, RegionEndpoint.GetBySystemName(region)));

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();


builder.Services.AddDbContext<FilesearchDbContext>(options =>
{
    options.UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))
    );
});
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
