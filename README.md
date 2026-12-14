# n20-pad

A text pad to share text between devices, like dontpad: open any address such as `/shopping`, type, and the text
is there on your other devices. ASP.NET Core 10 + Blazor (Interactive Server), with no JavaScript of our own.

The same image runs as two instances: a **public** one and a **private** one behind Cloudflare Access.
Data lives in PostgreSQL (CloudNativePG), so any number of replicas on any node see the same pads.

Milestones done: 1 (skeleton, health endpoints, chart). Pads come in milestone 2.

| Path | What |
| --- | --- |
| `/` | Home page |
| `/healthz` | Liveness: `Healthy` while the process runs |
| `/readyz` | Readiness: runs checks tagged `ready` (the database, from milestone 2) |

## Develop

```sh
dotnet test                          # xUnit v3 on Microsoft.Testing.Platform
dotnet run --project src/Pad.Web
helm unittest charts/n20-pad         # chart tests (helm-unittest plugin)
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

To release, push a tag `vX.Y.Z`. CI then publishes image `ghcr.io/n20amaral/n20-pad:X.Y.Z` and chart
`oci://ghcr.io/n20amaral/charts/n20-pad` version `X.Y.Z` (appVersion `X.Y.Z`).

## Layout

- `src/Pad.Web`: Blazor host, pages, health endpoints
- `tests/Pad.Tests`: integration tests with `WebApplicationFactory`
- `charts/n20-pad`: Helm chart and its tests
