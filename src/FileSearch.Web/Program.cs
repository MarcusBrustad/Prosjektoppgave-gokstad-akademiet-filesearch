using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using FileSearch.Web;
using FileSearch.Web.Models;
using FileSearch.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddHttpClient<IFilesearchApiClient, FilesearchApiClient>()
    .ConfigureHttpClient((sp, client) =>
    {
        // addres to
        client.BaseAddress = new Uri("https://localhost:7198");
    });

await builder.Build().RunAsync();
