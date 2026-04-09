using FileSearch.Core.Database;
using FileSearch.Core.Repository;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FileSearch.Core;

public static class CoreServiceExtensions
{
    public static IServiceCollection AddCoreServices(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FilesearchDbContext>(options =>
        {
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
        });

        services.AddScoped<IHashedContentRepository, HashedContentRepository>();
        services.AddScoped<IFileRepository, ElasticsearchFileRepository>();
        services.AddScoped<ITitleRepository, TitleRepository>();
        

        return services;
    }
}