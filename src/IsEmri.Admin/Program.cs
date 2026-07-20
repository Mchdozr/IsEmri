using IsEmri.Admin.Components;
using IsEmri.Application;
using IsEmri.Infrastructure;
using IsEmri.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Default") ?? "Data Source=../IsEmri.Api/isemri.db");
builder.Services.AddApplication();

var app = builder.Build();
await SeedData.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
