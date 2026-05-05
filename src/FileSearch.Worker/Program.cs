using FileSearch.Core.DependencyInjection;
using FileSearch.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<IndexingWorker>();
builder.Services.AddHostedService<AttachmentPipelineSetupService>();
builder.Services.AddHostedService<DeletionWorker>();
builder.Services.AddHostedService<ReconciliationWorker>();

builder.Services.AddCoreServices(builder.Configuration);
builder.Services.AddElasticsearch(builder.Configuration);
builder.Services.AddIndexingOptions(builder.Configuration);

var host = builder.Build();

host.Run();