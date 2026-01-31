# POS Microservices - Copilot Instructions

## Project Overview
This is a .NET Aspire v13 microservices project for a Point of Sale (POS) system with PostgreSQL databases.

## Architecture
- **POS.AppHost**: Aspire orchestrator managing all services and resources
- **POS.ServiceDefaults**: Shared service configuration (health checks, OpenTelemetry)
- **POS.ProductService**: Product catalog API with PostgreSQL
- **POS.OrderService**: Order management API with PostgreSQL
- **POS.InventoryService**: Inventory and stock management API with PostgreSQL
- **POS.Shared**: Shared models, DTOs, and enums

## Key Technologies
- .NET 9.0
- .NET Aspire 13.1.0
- Entity Framework Core 10.0
- PostgreSQL (via Aspire.Npgsql.EntityFrameworkCore.PostgreSQL)
- Docker (for PostgreSQL containers)

## Running the Project
1. Ensure Docker Desktop is running
2. Run: `dotnet run --project src/POS.AppHost`
3. Access the Aspire Dashboard from the terminal output

## Code Patterns
- Use minimal APIs with MapGroup for endpoint organization
- Use record types for DTOs
- Apply EF Core migrations on startup
- Follow repository pattern for data access
- Use Aspire's AddNpgsqlDbContext for database integration

## Naming Conventions
- Services end with "Service" (e.g., ProductService)
- Database contexts end with "DbContext" (e.g., ProductDbContext)
- DTOs use Request/Response suffix (e.g., CreateProductRequest, ProductResponse)
