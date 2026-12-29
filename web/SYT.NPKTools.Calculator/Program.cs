using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SYT.NPKTools.Calculator;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The whole calculation is local, so there is no HttpClient and no backend of any kind: the library
// is managed code with no dependencies, which is what lets the optimizer run in the browser. Nor is there
// anything to register: a calculator brings its own state.
await builder.Build().RunAsync();
