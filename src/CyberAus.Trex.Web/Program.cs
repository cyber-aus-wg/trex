using CyberAus.Trex.Web;
using CyberAus.Trex.Web.Services;
using CyberAus.Trex.Web.ViewModels;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault();
builder.RootComponents.Add<App>("#app");
builder.Services.AddMudServices();
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
});
builder.Services.AddScoped<TrexApiClient>();
builder.Services.AddSingleton<WizardState>();
await builder.Build().RunAsync();
