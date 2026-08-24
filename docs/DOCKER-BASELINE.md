# NPlatform Docker Baseline

This file records the deliberate base-image choices for the first local/demo
Docker stack. The same values are mirrored in `.env.example` so Compose and
Dockerfiles can consume them in the next stages.

| Purpose | Pinned image | Reason |
| --- | --- | --- |
| Frontend build/runtime | `oven/bun:1.3.14-alpine` | Matches the Bun version used to generate the current lock file locally. |
| Frontend SSR runtime | `node:24.14.1-alpine3.22` | Runs Nitro's `node-server` output on an exact Node 24 LTS patch. |
| .NET build | `mcr.microsoft.com/dotnet/sdk:10.0.302-noble` | Matches `backend/global.json`. |
| ASP.NET runtime | `mcr.microsoft.com/dotnet/aspnet:10.0.10-noble` | Matches the .NET 10 patch level used by the API packages. |
| Gateway | `nginx:1.30.4-alpine3.24` | Exact stable Nginx and Alpine versions; no moving `latest` tag. |
| Database | `mcr.microsoft.com/mssql/server:2025-CU8-ubuntu-24.04` | Exact SQL Server 2025 cumulative update and OS base. |

## Update policy

Base images are not updated implicitly. A version change must be reviewed,
built and tested through frontend build, backend tests, migration, login/CSRF,
QR survey and persistence checks. Production may additionally pin registry
digests after multi-architecture image selection is finalized.

SQL Server Developer edition is suitable for local development and demos, not
an automatic production licensing decision. Production licensing or a managed
database must be selected separately.
