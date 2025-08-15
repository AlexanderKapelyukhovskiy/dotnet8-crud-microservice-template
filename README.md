# .NET 8 CRUD Microservice Template (Vertical Slices + Postgres + RabbitMQ)

A pragmatic, production-lean template for Linux containers. Includes:
- Minimal APIs with **Vertical Slices** (one folder per use case)
- **EF Core + Npgsql** (Postgres) with resilient connections
- **MassTransit** (RabbitMQ) for messaging (optional; enabled via config)
- **OpenTelemetry** (traces/metrics/logs) and **Serilog** structured logging
- Health (`/health`) and readiness (`/ready`) endpoints
- Multi-stage **Dockerfile** (non-root) and **docker-compose** for local deps
- Basic testing project scaffold

> Copy this repo to start a new CRUD microservice. Rename `Acme.Products` to your service name.

## Quick start (local)
```bash
# 1) Run infra (Postgres + RabbitMQ + Jaeger)
docker-compose build

# 2) Build & run the service
docker-compose up -d

# 3) Check health
curl http://localhost:8080/health
curl http://localhost:8080/ready

# 4) Try the API
curl -Method POST -Uri http://localhost:8080/products -Headers @{ "Content-Type" = "application/json" } -Body '{"name":"Coffee","price":12.5}'
curl http://localhost:8080/products
```

## Environment variables
| Name | Default | Description |
|------|---------|-------------|
| `ASPNETCORE_URLS` | `http://+:8080` | Kestrel binding |
| `ConnectionStrings__Default` | `Host=localhost;Port=5432;Database=products;Username=postgres;Password=postgres` | Postgres |
| `Messaging__Enabled` | `false` | Turn MassTransit on/off |
| `Messaging__Broker` | `rabbitmq` | `rabbitmq` or `none` (Kafka wiring left as exercise) |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | `http://localhost:4317` | OTLP endpoint |
| `Serilog__MinimumLevel__Default` | `Information` | Log level |

## Migrations
```bash
# Add EF tool if needed
dotnet tool install --global dotnet-ef

# Create initial migration
dotnet ef migrations add InitialCreate --project src/Acme.Products

# Apply
dotnet ef database update --project src/Acme.Products
```

## Notes
- For simple CRUD, MediatR is intentionally omitted—handlers are plain classes registered in DI.
- Kafka: start with RabbitMQ; migrate to Kafka only if streaming/replay is required.
- Use your cloud secrets manager in production (Key Vault/Secrets Manager), not appsettings.json.
