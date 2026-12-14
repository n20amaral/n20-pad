using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Pad.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// No HTTPS redirection or HSTS: TLS ends at Cloudflare, and cloudflared
// reaches the pod over plain HTTP inside the cluster.

app.UseAntiforgery();

// Liveness: the process is up. Runs no registered checks, so a broken dependency
// never makes Kubernetes restart the pod.
app.MapHealthChecks("/healthz", new HealthCheckOptions { Predicate = _ => false });
// Readiness: checks tagged "ready" (the database, from milestone 2).
app.MapHealthChecks("/readyz", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
