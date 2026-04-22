using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Elastic.Clients.Elasticsearch;
using FileSearch.Core.Configuration;
using FileSearch.Core.Database;
using FileSearch.Core.Repository;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services;
using FileSearch.Core.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileSearch.Core.DependencyInjection;

public static class CoreServiceExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCoreServices(Action<DatabaseOptions> configureOptions)
        {
            services.Configure(configureOptions);
            
            var options = new DatabaseOptions();
            configureOptions(options);
            
            var connectionString = options.DefaultConnection;
            
            services.AddDbContext<FilesearchDbContext>(ob => 
                ob.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));
            
            services.AddScoped<IHashedContentRepository, HashedContentRepository>();
            services.AddScoped<IElasticsearchFileRepository, ElasticsearchFileRepository>();
            services.AddScoped<IIndexedPathRepository, IndexedPathRepository>();
            services.AddScoped<IFilesearchService, FilesearchService>();
            services.AddScoped<IFileProcessingService, FileProcessingService>();
            services.AddScoped<IDeleteFileService, DeleteFileService>();
            
            return services;
        }
        public IServiceCollection AddCoreServices(IConfiguration configuration)
        {
           return services.AddCoreServices(options =>
           {
               options.DefaultConnection = configuration.GetConnectionString("DefaultConnection");
           });
        }

        
        public IServiceCollection AddS3(IConfiguration configuration)
        {
            return services.AddS3(options => 
                configuration.GetSection(S3Options.SectionName).Bind(options));
        }

        public IServiceCollection AddS3(Action<S3Options> configureOptions)
        {
            // 1. Registrer options i DI-systemet
            services.Configure(configureOptions);
            
            // 2. Vi må "bygge" en instans for å konfigurere klienten her og nå
            var options = new S3Options();
            configureOptions(options);
            
            var credentials = new BasicAWSCredentials(options.AccessKey, options.SecretKey);
            var bucketName = options.BucketName;
            var config = new AmazonS3Config
            {
                RegionEndpoint = RegionEndpoint.GetBySystemName(options.Region)
            };

            services.AddSingleton<IAmazonS3>(new AmazonS3Client(credentials, config));
            services.AddScoped<IS3Repository>(sp =>
                new S3Repository(sp.GetRequiredService<AmazonS3Client>(), bucketName));
            
            return services;
        }


        public IServiceCollection AddElasticsearch(IConfiguration configuration)
        {
            return services.AddElasticsearch(options =>
                configuration.GetSection(ElasticsearchOptions.SectionName).Bind(options));
        }
        
        public IServiceCollection AddElasticsearch(Action<ElasticsearchOptions> configureOptions)
        {
            services.Configure(configureOptions);
            
            var options = new ElasticsearchOptions();
            configureOptions(options);

            var settings = new ElasticsearchClientSettings(new Uri(options.Url))
                .DefaultIndex(options.DefaultIndex);

            services.AddSingleton(new ElasticsearchClient(settings));
            
            return services;
        }

        public IServiceCollection AddIndexingOptions(IConfiguration configuration)
        {
            return services.AddIndexingOptions(options => 
                configuration.GetSection(IndexingOptions.SectionName).Bind(options));
        }
        
        public IServiceCollection AddIndexingOptions(Action<IndexingOptions> configureOptions)
        {
            services.Configure<IndexingOptions>(configureOptions);
            return services;
        }
    }
}