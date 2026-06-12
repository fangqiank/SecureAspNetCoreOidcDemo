# SecureAspNetCoreOidcDemo / ASP.NET Core OIDC 安全认证示例

A demo application showing how to secure a **Blazor WebAssembly + ASP.NET Core API** with OIDC/JWT authentication — supporting both **Microsoft Entra ID** (production) and a **local dev auth bypass** (no Azure required).

![Architecture](SecureAspNetCoreOidcDemo-architecture.svg)

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Frontend | Blazor WebAssembly (standalone), .NET 10 |
| Backend | ASP.NET Core Minimal API + Controllers, .NET 10 |
| Auth (Prod) | Microsoft Entra ID (Azure AD) — OIDC + JWT Bearer |
| Auth (Dev) | Local RSA-2048 JWT signing & validation |
| API Docs | Scalar (OpenAPI 3.0) |

## Module Overview

| Module | Project | Responsibility |
|--------|---------|----------------|
| **API** | `SecureAspNetCoreOidcDemo.Api` | REST API with JWT auth, CRUD endpoints, CORS, OpenAPI |
| **Client** | `SecureAspNetCoreOidcDemo.Client` | Blazor WASM SPA with OIDC/dev auth, game management UI |

## Quick Start

```bash
# Build
dotnet build SecureAspNetCoreOidcDemo.slnx

# Run API (terminal 1)
cd SecureAspNetCoreOidcDemo.Api && dotnet run        # https://localhost:7000

# Run Client (terminal 2)
cd SecureAspNetCoreOidcDemo.Client && dotnet run      # https://localhost:5001
```

### Dev Mode (No Azure Required)

Dev mode is enabled by default in `appsettings.Development.json` (`"UseDevAuth": true`).

- Client fetches a JWT from `GET /api/dev/token` (no Entra ID needed)
- API validates JWT against the same RSA key that signed it
- Token is persisted in browser cookie with auto-refresh on expiry or API restart

### Production Mode (Entra ID)

1. Replace placeholder values in `Api/appsettings.json` (`EntraId:TenantId`, `EntraId:ClientId`)
2. Replace placeholder values in `Client/wwwroot/appsettings.json` (`EntraId:Authority`, `EntraId:ClientId`)
3. Update `api://YOUR_API_CLIENT_ID/games:all` in `Client/Program.cs` to match your API's exposed scope
4. Set `UseDevAuth` to `false`

## API Endpoints

### Games CRUD (`api/games`)

| Method | Endpoint | Policy | Description |
|--------|----------|--------|-------------|
| `GET` | `/api/games` | `read_access` | List all games |
| `GET` | `/api/games/{id}` | `read_access` | Get game by ID |
| `POST` | `/api/games` | `write_access` | Create a new game |
| `PUT` | `/api/games/{id}` | `write_access` | Update a game |
| `DELETE` | `/api/games/{id}` | `write_access` | Delete a game |

### Dev Token (dev mode only)

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| `GET` | `/api/dev/token` | Anonymous | Issue a dev JWT (1h expiry) |

### Authorization Policies

| Policy | Required `scp` Claim |
|--------|---------------------|
| `read_access` | `games:all` or `Games.Read` |
| `write_access` | `games:all` or `Games.Write` |

## Example Requests

```bash
# Get a dev token
TOKEN=$(curl -s https://localhost:7000/api/dev/token -k)

# List all games
curl -H "Authorization: Bearer $TOKEN" https://localhost:7000/api/games -k

# Create a game
curl -X POST https://localhost:7000/api/games -k \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"title":"Halo Infinite","genre":"FPS","price":59.99}'

# Delete a game
curl -X DELETE https://localhost:7000/api/games/1 -k \
  -H "Authorization: Bearer $TOKEN"
```

## Key Files

| File | Role |
|------|------|
| `Api/Program.cs` | Auth, policies, CORS, OpenAPI, dev token endpoint |
| `Api/Controllers/GamesController.cs` | CRUD with `[Authorize(Policy=...)]` |
| `Api/Services/DevTokenService.cs` | RSA-2048 JWT signing (static key) |
| `Client/Program.cs` | OIDC / dev auth DI, HttpClient pipeline |
| `Client/Services/DevAuthenticationStateProvider.cs` | Auth state + cookie + token refresh |
| `Client/Services/DevBearerTokenHandler.cs` | Attach JWT + auto-refresh on 401 |
| `Client/Services/GameService.cs` | Typed HTTP client for API |
| `Client/Pages/Index.razor` | Game list with CRUD UI |
| `Client/Pages/GameEdit.razor` | Create / edit game form |
| `Client/Shared/LoginDisplay.razor` | Login/logout (dev + prod) |

## Auth Flow

### Dev Mode
```
Browser → GET /api/dev/token → API (DevTokenService signs JWT with RSA)
Browser ← JWT
Browser → GET /api/games (Authorization: Bearer <jwt>) → API (validates with same RSA key)
Browser ← 200 OK + games
```

### Production
```
Browser → OIDC redirect → Entra ID → Authorization Code
Browser → Token exchange → Entra ID → Access Token (JWT)
Browser → GET /api/games (Authorization: Bearer <jwt>) → API (validates via Entra ID JWKS)
Browser ← 200 OK + games
```
