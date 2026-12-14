# n20-pad

A text pad to share text between devices, like dontpad: open any address such as `/shopping`, type, and the text
is there on your other devices. ASP.NET Core 10 + Blazor (Interactive Server), with no JavaScript of our own.

The same image runs as two instances: a **public** one and a **private** one behind Cloudflare Access.
Data lives in PostgreSQL (CloudNativePG), so any number of replicas on any node see the same pads.

Milestones done: 1 (skeleton, health endpoints, chart), 2 (pads in Postgres, save button). Autosave and live sync come in milestone 3.

| Path | What |
| --- | --- |
| `/` | Home page: a form to open a pad by name |
| `/{name}` | The pad, e.g. `/shopping` or `/work/notes` (a-z, 0-9, `-`, `_`, `/`; case-insensitive) |
| `/healthz` | Liveness: `Healthy` while the process runs |
| `/readyz` | Readiness: the database answers |

## Configuration

| Setting | Env var | What |
| --- | --- | --- |
| `ConnectionStrings:Pad` | `ConnectionStrings__Pad` | Npgsql connection string. Required. |
| `Pad:MaxBytes` | `Pad__MaxBytes` | Largest pad in UTF-8 bytes (default 65536). |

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
and a ClusterIP Service with `sessionAffinity: ClientIP` because a Blazor Server circuit lives in one pod.
No Ingress: Cloudflare Tunnel points at the Service.

Database values are required: `database.host` (e.g. the CloudNativePG `-rw` Service), `database.port` (5432),
`database.name`, and `database.secretName` (a Secret with `username` and `password`). Each install or upgrade
first runs a `pre-install,pre-upgrade` hook Job with `--migrate`, so replicas never migrate concurrently.
`pad.maxBytes` sets the size limit.

To release, push a tag `vX.Y.Z`. CI then publishes image `ghcr.io/n20amaral/n20-pad:X.Y.Z` and chart
`oci://ghcr.io/n20amaral/charts/n20-pad` version `X.Y.Z` (appVersion `X.Y.Z`).

## Layout

- `src/Pad.Core`: pad names, options, the `IPadStore` interface
- `src/Pad.Web`: Blazor host, pages, health endpoints, EF Core store and migrations (`Data/`)
- `tests/Pad.Tests`: unit, bUnit component, and integration tests (`WebApplicationFactory` + real Postgres)
- `charts/n20-pad`: Helm chart and its tests
