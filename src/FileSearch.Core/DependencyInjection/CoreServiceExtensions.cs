using Elastic.Clients.Elasticsearch;
using FileSearch.Core.Configuration;
using FileSearch.Core.Database;
using FileSearch.Core.Models;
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
            services.AddScoped<INotIndexedPathRepository, NotIndexedPathRepository>();
            services.AddScoped<IFilesearchService, FilesearchService>();
            services.AddScoped<IFileProcessingService, FileProcessingService>();
            services.AddScoped<IDeleteFileService, DeleteFileService>();
            services.AddScoped<IIndexingWorkerService, IndexingWorkerService>();
            services.AddScoped<IDeletionWorkerService, DeletionWorkerService>();
            services.AddScoped<IIndexingOptionsRepository, IndexingOptionsRepository>();
            services.AddScoped<IReconciliationWorkerService, ReconciliationWorkerService>();
            
            return services;
        }
        public IServiceCollection AddCoreServices(IConfiguration configuration)
        {
           return services.AddCoreServices(options =>
           {
               options.DefaultConnection = configuration.GetConnectionString("DefaultConnection");
           });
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
                .DefaultIndex(options.DefaultIndex)
                .DefaultMappingFor<FileDocument>(m => m
                    .IdProperty(p => p.Id));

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