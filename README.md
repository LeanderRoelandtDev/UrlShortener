# UrlShortener
 
A full-stack URL shortener built to practice clean architecture, caching, containerization and API protection.
 
Users register and log in, create short links, manage them, and anyone can follow a short code to be redirected to the original URL. Each redirect increments a click counter.
 
<!-- Add a screenshot or short GIF here: dashboard, redirect, and the 429 message -->
 
## Tech stack
 
| Area | Technology |
|---|---|
| API | ASP.NET Core (.NET 10), EF Core, JWT authentication (cookie) |
| Frontend | Blazor WebAssembly |
| Database | PostgreSQL 17 |
| Cache | Redis 7 |
| Containers | Docker, Docker Compose |
 
## Architecture
 
### Project layers
 
Dependencies point inward. `Core` defines interfaces (repositories, `ICacheService`), and `Infrastructure` and `Caching` implement them. `Core` has no reference to Redis or the database provider. The API is the composition root, so it is the only place that wires everything together.
 
```mermaid
graph TD
    Client -. HTTP .-> API
    Client --> DTO
    API --> Core
    API --> DTO
    API -. DI .-> Infrastructure
    API -. DI .-> Caching
    Infrastructure --> Core
    Caching --> Core
    Core --> Domain
    Core -->|"Only to avoid extra mapping"| DTO
```
 
| Project | Responsibility |
|---|---|
| `UrlShortener.Domain` | Entities, no dependencies |
| `UrlShortener.Core` | Services, business rules, repository and cache interfaces, custom exceptions |
| `UrlShortener.DTO` | Request and response models shared by the API and the client |
| `UrlShortener.Infrastructure` | EF Core, PostgreSQL repositories |
| `UrlShortener.Caching` | Redis implementation of `ICacheService` |
| `UrlShortener.Api` | Controllers, authentication, CORS, rate limiting, dependency registration |
| `UrlShortener.Client` | Blazor WebAssembly frontend |
 
### Runtime
 
```mermaid
graph LR
    Browser["Browser (Blazor WASM)"] -->|HTTPS| API
    subgraph Docker network
        API -->|redis:6379| Redis
        API -->|db:5432| Postgres
    end
```
 
The API, Redis and PostgreSQL run as separate containers on a private Docker network and reach each other by service name. Blazor runs in the browser and calls the API through a published port.
 
## Getting started
 
### Prerequisites
 
- Docker Desktop
- .NET 10 SDK
- Visual Studio (or any editor with the .NET SDK)

### 1. One-time setup (Windows, Visual Studio)

```bash
dotnet dev-certs https --trust
dotnet user-secrets set "Setup" "done" --project UrlShortener.Api
```

Run both from the solution root. Accept the Windows prompt for the first command. The second creates the user secrets file that Visual Studio needs to store the HTTPS certificate password.
 
### 2. Start the application
 
In the startup dropdown in Visual Studio, select the **Docker startup** profile and press the green arrow.

The profile starts `docker-compose` and `UrlShortener.Client` together. Nothing else needs to be configured:

- `appsettings.json` and `docker-compose.yml` contain default values for the database password and the JWT key.
- Docker pulls Redis and PostgreSQL, builds the API, and starts everything.
- The API creates the database tables on startup.
- The client opens in your browser and talks to the API at `https://localhost:5001`.
 
## Key decisions
 
### Caching: cache-aside with Redis
 
The service layer checks the cache first. On a miss it loads from the database, stores the result, and returns it. Redis never talks to the database, so the cache stays a swappable, independent component behind an `ICacheService` interface.
 
| Key | Value | TTL | Invalidated on |
|---|---|---|---|
| `url:{shortCode}` | Original URL for a redirect | 6 hours | Edit, delete |
| `urls:user:{userId}` | A user's full URL list | 30 seconds | Create, edit, delete |
 
- Click counts are never cached on their own. The redirect path always increments the counter in the database, and the cached list simply accepts counts that are up to 30 seconds old.
- "Not found" results are not cached.
- The cache is fail-open. If Redis is unreachable, the cache service logs a warning and treats it as a miss, so the API falls back to the database instead of failing.
- Every cached entry has a mandatory expiration time, ensuring outdated data is automatically removed.
 
### Rate limiting: built-in ASP.NET Core token bucket
 
Implemented with the built-in middleware (`AddRateLimiter` / `UseRateLimiter`), no extra packages or servers.
 
| Policy | Applied to | Partition | Bucket | Refill |
|---|---|---|---|---|
| `authRateLimit` | Login | Client IP | 5 | 1 token every 12 seconds |
| `createUrl` | Create URL | User ID (IP as fallback) | 10 | 1 token every 60 seconds |
 
- Exceeded limits return `429 Too Many Requests` with a generic message. No wait time is returned, so a client cannot time its retries precisely.
- The limiter runs after CORS, so the 429 response still carries CORS headers and the browser can read it.
- Redirects are intentionally not limited. They are the hot path and are better watched through logging and monitoring.
 
## Key Features

- Redis caching with automatic expiration and fail-open behaviour.
- Rate limiting to control excessive API requests.
- PostgreSQL persistence using Entity Framework Core.
- Docker Compose for running the API, database and Redis.
- Clean Architecture with separate API, Core, Domain, Infrastructure and Caching projects.
 
