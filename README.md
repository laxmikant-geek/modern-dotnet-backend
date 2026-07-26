# Modern .NET Backend Roadmap

Companion code for the ten-part **[Modern .NET Backend Roadmap](https://geeksarray.com/series/modern-dotnet-backend-roadmap)** series on geeksarray.com — one production-shaped backend built step by step on **.NET 10**, with every claim in the articles verified against this codebase.

## The series

| Part | Article | What it covers here |
|---|---|---|
| 1 | [Clean Architecture](https://geeksarray.com/blog/modern-dotnet-backend-part-1-clean-architecture) | Solution layout, dependency rule, domain invariants (`Product.Reserve`) |
| 2 | [Repository Pattern](https://geeksarray.com/blog/modern-dotnet-backend-part-2-repository-pattern) | `IProductRepository` port + `EfProductRepository` adapter |
| 3 | [Dapper for Fast Reads](https://geeksarray.com/blog/modern-dotnet-backend-part-3-dapper) | `DapperProductReadQueries` read model beside EF Core |
| 4 | [JWT Authentication](https://geeksarray.com/blog/modern-dotnet-backend-part-4-jwt-authentication) | `/auth/token`, bearer validation, role-based `[Authorize]` |
| 5 | [Caching](https://geeksarray.com/blog/modern-dotnet-backend-part-5-caching) | `IMemoryCache` + `GetOrCreateAsync` on `/products/low-stock` |
| 6 | [Docker](https://geeksarray.com/blog/modern-dotnet-backend-part-6-docker) | Multi-stage `Dockerfile`, non-root user, `.dockerignore` |
| 7 | [Azure Deployment](https://geeksarray.com/blog/modern-dotnet-backend-part-7-azure-deployment) | Container Apps, ACR, secrets, Bicep |
| 8 | [CI/CD with GitHub Actions](https://geeksarray.com/blog/modern-dotnet-backend-part-8-ci-cd) | [`ci.yml`](.github/workflows/ci.yml) — build, smoke test, image |
| 9 | [Microservices, Honestly](https://geeksarray.com/blog/modern-dotnet-backend-part-9-microservices) | Boundaries, costs, the modular-monolith launchpad |
| 10 | [Observability with OpenTelemetry](https://geeksarray.com/blog/modern-dotnet-backend-part-10-observability) | OTel tracing/metrics wired in `Program.cs` |

## Project structure

```text
ModernDotNetBackend.sln
└── src/
    ├── Roadmap.Domain           entities + invariants (no references)
    ├── Roadmap.Application      use cases + ports          → Domain
    ├── Roadmap.Infrastructure   EF Core, Dapper adapters   → Application
    └── Roadmap.Api              controllers, JWT, OTel     → Infrastructure
```

Dependencies point strictly inward — the domain and application layers compile without EF Core or ASP.NET Core.

## Run it

```bash
dotnet run --project src/Roadmap.Api
```

The API seeds a SQLite database on first start. Try it:

```bash
# public reads (EF Core repository / Dapper + cache)
curl http://localhost:5152/products
curl http://localhost:5152/products/low-stock

# get a token (demo credentials)
curl -X POST http://localhost:5152/auth/token \
  -H "Content-Type: application/json" \
  -d '{"username":"demo","password":"demo123!"}'

# authorized write (role: manager)
curl -X POST http://localhost:5152/products \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"name":"Webcam","price":59,"stock":9}'

# domain invariant → 409
curl -X POST "http://localhost:5152/products/2/reserve?quantity=99" \
  -H "Authorization: Bearer <token>"
```

Watch the console while you do — OpenTelemetry prints a span for every request.

## Run it in Docker

```bash
docker build -t roadmap-api .
docker run --rm -p 8085:8080 roadmap-api
curl http://localhost:8085/products
```

## Requirements

- .NET 10 SDK (Docker route needs only Docker)

## More from GeeksArray

Deep-dive .NET, SQL Server, and architecture articles at **[geeksarray.com](https://geeksarray.com/blog)** · [LinkedIn](https://www.linkedin.com/company/82497437) · [YouTube](https://www.youtube.com/@GeeksArrayAI)
