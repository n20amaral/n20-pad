# n20-pad

A text pad to share text between devices, like dontpad: open any address such as `/shopping`, type, and the text
is there on your other devices. ASP.NET Core 10 + Blazor (Interactive Server), with no JavaScript of our own.

The same image runs as two instances: a **public** one and a **private** one behind Cloudflare Access.
Data lives in PostgreSQL (CloudNativePG), so any number of replicas on any node see the same pads.

Milestones done: 1 (skeleton, health endpoints, chart), 2 (pads in Postgres), 3 (autosave, live sync between devices and replicas, shared Data Protection keys), 4 (private mode, public expiry and save rate limit), 5 (Terminal design: dark, IBM Plex Mono, size counter).

| Path | What |
| --- | --- |
| `/` | Home page: a form to open a pad by name |
| `/{name}` | The pad, e.g. `/shopping` or `/work/notes` (a-z, 0-9, `-`, `_`, `/`; case-insensitive) |
| `/healthz` | Liveness: `Healthy` while the process runs |
| `/readyz` | Readiness: the database answers |

## How live sync works

- Typing sends each change to the server over Blazor's connection (`@bind:event="oninput"`); the page saves
  1 second after the last keystroke, and right away if the page closes with unsaved typing.
- Every save runs `pg_notify('pad_changed', <name>)` in the same transaction. Each replica keeps one connection
  doing `LISTEN pad_changed` (`PostgresPadChanges`) and tells the open pages for that pad to reload. It reconnects
  after a failover and then asks every open page to reload, in case it missed something.
- A page with unsaved typing ignores updates from elsewhere; its own save then wins (last write wins).
- Data Protection keys (antiforgery, Blazor state) are in Postgres, so all replicas share them.
- The page opens Blazor's connection as one WebSocket with no negotiate request (`skipNegotiation`, in
  `App.razor`). Cloudflare Tunnel sends each request to any replica, so a negotiate on one pod followed by a
  WebSocket on another used to fail; a single WebSocket stays on the pod that accepted it for the whole circuit.

## Configuration

| Setting | Env var | What |
| --- | --- | --- |
| `ConnectionStrings:Pad` | `ConnectionStrings__Pad` | Npgsql connection string. Required. |
| `Pad:Mode` | `Pad__Mode` | `Public` (default) or `Private`. |
| `CloudflareAccess:TeamDomain` | `CloudflareAccess__TeamDomain` | Private mode: `https://<team>.cloudflareaccess.com` (also the token issuer). Required. |
| `CloudflareAccess:Audience` | `CloudflareAccess__Audience` | Private mode: the Access application's AUD tag. Required. |
| `Pad:MaxBytes` | `Pad__MaxBytes` | Largest pad in UTF-8 bytes (default 65536). |
| `Pad:ExpireAfterDays` | `Pad__ExpireAfterDays` | Delete pads not saved for this many days, checked hourly (default 0 = never). |
| `Pad:SavesPerMinute` | `Pad__SavesPerMinute` | Saves per client IP (`CF-Connecting-IP`) per minute, per replica (default 0 = no limit). |
| `Pad:RecentPads` | `Pad__RecentPads` | How many recently opened pads the home page lists (default 0 = off, nothing recorded). Private instance only. |

In **private mode** every request except `/healthz` and `/readyz` needs a valid `Cf-Access-Jwt-Assertion`
(right issuer, audience and signature from the team's certs), so even a tunnel or Access misconfiguration exposes
nothing. Who may log in is the Access policy's job. The app refuses to start in private mode without both settings.

## Develop

Needs a local Postgres (Development uses `Host=localhost;Database=pad;Username=postgres;Password=postgres`).

```sh
export PAD_TEST_POSTGRES="Host=localhost;Username=postgres;Password=postgres"   # tests make their own databases
dotnet test                                   # xUnit v3 on Microsoft.Testing.Platform, bUnit for components
dotnet run --project src/Pad.Web -- --migrate # apply migrations, then exit
dotnet run --project src/Pad.Web
helm unittest charts/n20-pad                  # chart tests (helm-unittest plugin)
dotnet ef migrations add <Name> --project src/Pad.Web --output-dir Data/Migrations
```

Work test-first: write a failing test, make it pass, then refactor.

## Container image

Built by the .NET SDK, no Dockerfile. Base image is chiseled Ubuntu (no shell), non-root user `app`, port 8080.

```sh
dotnet publish src/Pad.Web -c Release -t:PublishContainer   # to local Docker
```

CI pushes `ghcr.io/n20amaral/n20-pad:latest` and `:sha-<commit>` on every push to `main`.

## Helm chart and releases

The chart is in `charts/n20-pad`. It runs 2 replicas spread across nodes, a PodDisruptionBudget keeping one up,
and a ClusterIP Service with no session affinity (`service.sessionAffinity`, default `None`). Behind Cloudflare Tunnel
the client IP is a cloudflared pod, so ClientIP affinity would not pin a browser to a replica: the single-WebSocket
start (above) is what keeps a circuit on one pod. So that a reconnect after a dropped connection returns to the same
pod, homelab-gitops puts cookie stickiness on Cilium's Envoy in front of the Service (a CiliumEnvoyConfig with a
Maglev cookie hash); Cilium refuses that redirect for Services with ClientIP affinity, hence `None`.
No Ingress: Cloudflare Tunnel points at the Service.

Database values are required: `database.host` (e.g. the CloudNativePG `-rw` Service), `database.port` (5432),
`database.name`, and `database.secretName` (a Secret with `username` and `password`). Each install or upgrade
first runs a `pre-install,pre-upgrade` hook Job with `--migrate`, so replicas never migrate concurrently.
`mode` (`Public`/`Private`), `cloudflareAccess.teamDomain` and `.audience` (required when private), and
`pad.maxBytes`, `pad.expireAfterDays`, `pad.savesPerMinute`, `pad.recentPads` configure each instance. Suggested values:

| | Public | Private |
| --- | --- | --- |
| `mode` | `Public` | `Private` |
| `pad.maxBytes` | `65536` | `1048576` |
| `pad.expireAfterDays` | `30` | `0` |
| `pad.savesPerMinute` | `60` | `0` |
| `pad.recentPads` | `0` | `10` |
| `database.name` | `pad_public` | `pad_private` |

To release, push a tag `vX.Y.Z`. CI then publishes image `ghcr.io/n20amaral/n20-pad:X.Y.Z` and chart
`oci://ghcr.io/n20amaral/charts/n20-pad` version `X.Y.Z` (appVersion `X.Y.Z`).

## Layout

- `src/Pad.Core`: pad names, options, the `IPadStore` interface
- `src/Pad.Web`: Blazor host, pages, health endpoints, EF Core store and migrations (`Data/`)
- `tests/Pad.Tests`: unit, bUnit component, and integration tests (`WebApplicationFactory` + real Postgres)
- `charts/n20-pad`: Helm chart and its tests
