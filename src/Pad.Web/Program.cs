using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pad.Core;
using Pad.Web.Auth;
using Pad.Web.Components;
using Pad.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.Configure<PadOptions>(builder.Configuration.GetSection(PadOptions.Section));
var mode = builder.Configuration.GetSection(PadOptions.Section).Get<PadOptions>()?.Mode ?? PadMode.Public;
if (mode == PadMode.Private)
{
    builder.Services.AddCloudflareAccessForEverything();
}
else
{
    builder.Services.AddAuthentication();
    builder.Services.AddAuthorization();
}

// A textarea change reaches the server as one SignalR message. Allow the largest pad,
// even if every character is JSON-escaped (6 bytes), plus room for the envelope.
builder.Services.AddOptions<HubOptions>().Configure<IOptions<PadOptions>>((hub, pad) =>
    hub.MaximumReceiveMessageSize = pad.Value.MaxBytes * 6L + 32 * 1024);

var connectionString = builder.Configuration.GetConnectionString("Pad")
    ?? throw new InvalidOperationException("ConnectionStrings:Pad is required (env ConnectionStrings__Pad).");
builder.Services.AddDbContextFactory<PadDbContext>(o => o.UseNpgsql(connectionString));
// Keys for antiforgery tokens and Blazor's protected state, in Postgres so every replica
// (and every new pod after a restart) uses the same ones.
builder.Services.AddDataProtection()
    .SetApplicationName("n20-pad")
    .PersistKeysToDbContext<PadDbContext>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPadStore, EfPadStore>();
// Live sync: one LISTEN connection per replica, shared by all open pad pages.
builder.Services.AddSingleton(sp => new PostgresPadChanges(
    connectionString, sp.GetRequiredService<ILogger<PostgresPadChanges>>()));
builder.Services.AddSingleton<IPadChanges>(sp => sp.GetRequiredService<PostgresPadChanges>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<PostgresPadChanges>());
builder.Services.AddHostedService<PadExpiry>();
builder.Services.AddSingleton<SaveRateLimiter>();
builder.Services.AddSingleton(sp => new QuickPadNames(sp.GetRequiredService<IPadStore>()));

builder.Services.AddHealthChecks()
    .AddDbContextCheck<PadDbContext>("database", tags: ["ready"]);

var app = builder.Build();

// `--migrate`: apply database migrations and exit. The Helm chart runs this once per
// release in a Job, so several replicas never migrate at the same time.
// Locally: dotnet run --project src/Pad.Web -- --migrate
if (args.Contains("--migrate"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<PadDbContext>().Database.MigrateAsync();
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// No HTTPS redirection or HSTS: TLS ends at Cloudflare, and cloudflared
// reaches the pod over plain HTTP inside the cluster.

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Liveness: the process is up. Runs no registered checks, so a broken dependency
// never makes Kubernetes restart the pod.
app.MapHealthChecks("/healthz", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
// Readiness: checks tagged "ready" (the database).
app.MapHealthChecks("/readyz", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
