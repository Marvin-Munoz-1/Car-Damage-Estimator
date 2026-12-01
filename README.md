# Car Damage Estimator

Full-stack app for creating your own car damage estimates.

**Stack:** React + TypeScript (Vite) · ASP.NET Core (.NET 10, C#) · EF Core · Azure SQL · GitHub Actions · Azure free tiers

```
client/            React + TypeScript frontend (Vite)
api/               ASP.NET Core minimal API + EF Core
api.Tests/         xUnit integration tests
.github/workflows/ CI + deploy pipelines (dev / prod)
```

| Branch | Deploys to | Frontend | API | Database |
|---|---|---|---|---|
| `dev`  | Dev  | Static Web App (Free) | App Service F1 | Azure SQL free offer |
| `main` | Prod | Static Web App (Free) | App Service F1 | Azure SQL free offer |

Workflow: `feature/*` → PR into `dev` (CI runs) → merge (auto-deploys to dev) → PR `dev` → `main` → merge (auto-deploys to prod).

---

## 1. Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Node.js 22 LTS or newer
- Docker Desktop (for local SQL Server)
- Git, [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

## 2. Run locally

### Start SQL Server in Docker (same command on Windows and Mac)

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=LocalDev!Passw0rd" \
  -p 1433:1433 --name cde-sql -d mcr.microsoft.com/mssql/server:2022-latest
```

> Apple Silicon Macs: enable "Use Rosetta for x86/amd64 emulation" in Docker Desktop settings.

### Point the API at it (stored outside the repo with user-secrets)

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Server=localhost,1433;Database=CarDamageEstimator;User Id=sa;Password=LocalDev!Passw0rd;TrustServerCertificate=True" \
  --project api
```

### Create the first migration (one time, then commit the `api/Migrations` folder)

```bash
dotnet ef migrations add InitialCreate --project api
```

> Do this before the first run. EF Core refuses to migrate while the model has changes with no migration.

### Run both apps

```bash
dotnet run --project api          # http://localhost:5080  (migrations apply on startup in Development)
cd client && npm install && npm run dev   # http://localhost:5173
```

Check it: <http://localhost:5080/health> and the vehicle list at <http://localhost:5173>.
`api/api.http` has sample requests you can run from Rider.

### Tests

```bash
dotnet test CarDamageEstimator.slnx
```

---

## 3. Azure setup (one time per environment)

Use one region close to Chicago (e.g. **Central US**) for everything — the free SQL offer locks all free databases in a subscription to one region.

**First:** Cost Management → Budgets → create a $1 budget with an email alert.

| Resource | Dev | Prod |
|---|---|---|
| Resource group | `rg-cde-dev` | `rg-cde-prod` |
| Azure SQL server | `sql-cde` (shared) | — |
| Azure SQL database (**Apply free offer**) | `db-cde-dev` | `db-cde-prod` |
| App Service plan (Linux, **F1**) | `asp-cde` (shared) | — |
| Web App (runtime **.NET 10**, Linux) | `api-cde-dev` | `api-cde-prod` |
| Static Web App (**Free**, deployment source "Other") | `swa-cde-dev` | `swa-cde-prod` |

Names must be globally unique — add your initials if taken.

**Azure SQL:** on each free database, set the over-limit behavior to *auto-pause until next month*. In the server's Networking settings, allow Azure services and add your own IP.

### Web App settings (Settings → Environment variables)

| Name | Dev value | Prod value |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Staging` | `Production` |
| `Database__MigrateOnStartup` | `true` | `true` |
| `Cors__AllowedOrigins__0` | your dev Static Web App URL | your prod Static Web App URL |

Under **Connection strings**, add `DefaultConnection` (type *SQLAzure*) with the ADO.NET connection string from the matching database's *Connection strings* page.

---

## 4. GitHub setup

### Environments

Settings → Environments → create **`dev`** and **`prod`**. Give each one the same names:

| Kind | Name | Example (dev) |
|---|---|---|
| Variable | `API_APP_NAME` | `api-cde-dev` |
| Variable | `API_URL` | `https://api-cde-dev.azurewebsites.net` |
| Secret | `SWA_DEPLOYMENT_TOKEN` | Static Web App → Overview → *Manage deployment token* |
| Secret | `AZURE_CLIENT_ID` | from the app registration below |
| Secret | `AZURE_TENANT_ID` | `az account show --query tenantId -o tsv` |
| Secret | `AZURE_SUBSCRIPTION_ID` | `az account show --query id -o tsv` |

### Passwordless Azure login (OIDC)

```bash
az login
az ad app create --display-name gh-car-damage-estimator     # note the appId
az ad sp create --id <appId>

# Let it deploy to each resource group
az role assignment create --assignee <appId> --role "Website Contributor" \
  --scope /subscriptions/<subId>/resourceGroups/rg-cde-dev
az role assignment create --assignee <appId> --role "Website Contributor" \
  --scope /subscriptions/<subId>/resourceGroups/rg-cde-prod
```

Then in the portal: Microsoft Entra ID → App registrations → `gh-car-damage-estimator` → Certificates & secrets → **Federated credentials** → add two, scenario *GitHub Actions deploying Azure resources*, entity type **Environment**, one for `dev` and one for `prod`. `AZURE_CLIENT_ID` is the app's Application (client) ID.

### Branches

- Create `dev` from `main`.
- Settings → Branches → protect `main` (require PR + passing CI checks).

---

## Notes

- Free and shared App Service plans aren't meant for production workloads and have a daily CPU quota. The first request after idle is slow (cold start). Fine for a portfolio project.
- Never commit connection strings. Locally they live in user-secrets; in Azure they live in Web App settings.
