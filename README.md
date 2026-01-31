# POS Microservices with .NET Aspire v13

A demonstration project showcasing **distributed tracing** and **observability** in a microservices architecture using **.NET Aspire v13**.

## 🎯 Purpose

This project demonstrates how to achieve **end-to-end distributed tracing** across interconnected microservices using .NET Aspire. When a request flows through multiple services, Aspire automatically correlates the traces, allowing you to:

- **Visualize request flows** across service boundaries
- **Debug latency issues** by seeing timing for each service call
- **Understand dependencies** between microservices
- **Monitor errors** propagating through the system

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                    .NET Aspire Dashboard                        │
│              (Traces, Logs, Metrics, Resources)                 │
└─────────────────────────────────────────────────────────────────┘
                                │
        ┌───────────────────────┼───────────────────────┐
        │                       │                       │
        ▼                       ▼                       ▼
┌───────────────┐       ┌───────────────┐       ┌───────────────┐
│ ProductService│       │ OrderService  │       │InventoryService│
│   (PostgreSQL)│◄──────│   (PostgreSQL)│──────►│   (PostgreSQL) │
│               │       │               │       │                │
│ - Products    │       │ - Orders      │       │ - Stock Levels │
│ - Categories  │       │ - Order Items │       │ - Movements    │
└───────────────┘       └───────────────┘       └────────────────┘
        │                       │                       │
        └───────────────────────┼───────────────────────┘
                                ▼
                    ┌───────────────────────┐
                    │     PostgreSQL        │
                    │  (3 Databases)        │
                    │  - productdb          │
                    │  - orderdb            │
                    │  - inventorydb        │
                    └───────────────────────┘
```

### Services

| Service | Description |
|---------|-------------|
| **POS.AppHost** | Aspire orchestrator managing all services and the dashboard |
| **POS.ProductService** | Product catalog management API |
| **POS.OrderService** | Order processing with cross-service calls |
| **POS.InventoryService** | Stock and inventory management API |
| **POS.ServiceDefaults** | Shared configuration (OpenTelemetry, health checks) |
| **POS.Shared** | Shared models, DTOs, and enums |

## 🚀 Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (or .NET 9.0+)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for PostgreSQL containers)
- [.NET Aspire workload](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/setup-tooling)

### Install .NET Aspire Workload

```bash
dotnet workload update
dotnet workload install aspire
```

### Running with Aspire (Recommended)

This method provides the full observability experience with the Aspire Dashboard.

```bash
# Clone the repository
git clone https://github.com/nomiali5/POS-Microservices-with-.NET-Aspire-v13.git
cd pos-microservices-aspire

# Ensure Docker Desktop is running

# Run the Aspire AppHost
dotnet run --project src/POS.AppHost
```

The terminal will display a URL like:
```
Login to the dashboard at https://localhost:17283/login?t=<token>
```

Open this URL to access the **Aspire Dashboard**.

### Running with Docker Compose

For production-like deployment without Aspire orchestration:

```bash
# Build and run all containers
docker-compose up --build

# Access services at:
# - ProductService:   http://localhost:5001/swagger
# - OrderService:     http://localhost:5002/swagger
# - InventoryService: http://localhost:5003/swagger
# - pgAdmin:          http://localhost:5050
```

## 📊 Distributed Tracing Demo

The key feature of this project is the **distributed tracing** capability. Here's how to see it in action:

### Step 1: Open the Aspire Dashboard

After running `dotnet run --project src/POS.AppHost`, open the dashboard URL shown in the terminal.

### Step 2: Navigate to the Resources Tab

You'll see all running services:
- postgres (container)
- pgadmin (container)
- productservice (project)
- orderservice (project)
- inventoryservice (project)

Click on the **OrderService** endpoint to open its Swagger UI.

### Step 3: Get a Product ID

First, get a product ID from ProductService:
1. Click on the **ProductService** endpoint in the dashboard
2. Call `GET /api/products`
3. Copy one of the product IDs from the response

### Step 4: Trigger a Cross-Service Request

In OrderService Swagger UI, call **POST /api/orders/create-validated** with this payload:

```json
{
  "customerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "customerName": "John Doe",
  "items": [
    {
      "productId": "<paste-product-id-here>",
      "quantity": 2
    }
  ],
  "paymentMethod": 1
}
```

### Step 5: View the Distributed Trace

1. Go to the **Traces** tab in the Aspire Dashboard
2. Find the trace for your request (most recent at top)
3. Click to expand and see the full distributed trace:

```
OrderService: POST /api/orders/create-validated
    ├── HTTP GET productservice/api/products/{id}     ← ProductService call
    ├── HTTP GET inventoryservice/api/inventory/...   ← InventoryService check
    ├── HTTP POST inventoryservice/api/inventory/...  ← Stock adjustment
    └── Database: INSERT INTO Orders                  ← Local DB operation
```

### What You'll See in the Trace

- **Trace Correlation**: All service calls share the same trace ID
- **Timing Breakdown**: Duration of each service call in milliseconds
- **Dependency Graph**: Visual representation of service interactions
- **Span Details**: HTTP method, status codes, and timing for each call
- **Error Propagation**: If any service fails, you can trace exactly where

## 🔧 How Aspire Enables Distributed Tracing

### 1. Automatic Instrumentation

The `POS.ServiceDefaults` project configures OpenTelemetry for all services:

```csharp
builder.AddServiceDefaults(); // Adds OpenTelemetry, health checks, etc.
```

### 2. Service Discovery

Aspire provides built-in service discovery, allowing services to call each other by name:

```csharp
// In OrderService Program.cs
builder.Services.AddHttpClient("productservice", client =>
{
    client.BaseAddress = new Uri("https+http://productservice");
}).AddServiceDiscovery();
```

### 3. Trace Context Propagation

When OrderService calls ProductService, the trace context is automatically propagated via HTTP headers (W3C Trace Context standard), ensuring all operations are correlated under one trace.

### 4. Dashboard Visualization

The Aspire Dashboard aggregates traces from all services and displays:
- End-to-end request latency
- Service dependency graph
- Error rates and status codes
- Log correlation by trace ID

## 📡 API Endpoints

### ProductService

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/products | List all products |
| GET | /api/products/{id} | Get product by ID |
| GET | /api/products/sku/{sku} | Get product by SKU |
| POST | /api/products | Create new product |
| PUT | /api/products/{id} | Update product |
| DELETE | /api/products/{id} | Soft delete product |

### OrderService

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/orders | List all orders |
| GET | /api/orders/{id} | Get order by ID |
| POST | /api/orders | Create order (local only) |
| **POST** | **/api/orders/create-validated** | **Create order with cross-service validation** ⭐ |
| PUT | /api/orders/{id}/status | Update order status |
| GET | /api/orders/customer/{customerId} | Get orders by customer |

### InventoryService

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/inventory | List all inventory items |
| GET | /api/inventory/{id} | Get inventory by ID |
| GET | /api/inventory/product/{productId} | Get inventory by product |
| GET | /api/inventory/low-stock | Get low stock items |
| POST | /api/inventory | Create inventory item |
| PUT | /api/inventory/{id} | Update inventory item |
| POST | /api/inventory/adjust | Adjust stock levels |
| GET | /api/inventory/movements/{productId} | Get stock movement history |

## 🔑 Key Technologies

| Technology | Version | Purpose |
|------------|---------|---------|
| .NET | 10.0 | Runtime and SDK |
| .NET Aspire | 13.1.0 | Orchestration & Observability |
| Entity Framework Core | 10.0 | ORM for PostgreSQL |
| PostgreSQL | 16 | Database |
| OpenTelemetry | Built-in | Distributed tracing |
| Swagger/OpenAPI | 10.1.0 | API documentation |

## 📁 Project Structure

```
pos-microservices-aspire/
├── src/
│   ├── POS.AppHost/           # Aspire orchestrator
│   │   └── AppHost.cs         # Service & resource configuration
│   ├── POS.ServiceDefaults/   # Shared service configuration
│   │   └── Extensions.cs      # OpenTelemetry, health checks
│   ├── POS.ProductService/    # Product catalog API
│   │   ├── Program.cs         # Minimal API endpoints
│   │   └── Data/              # EF Core DbContext
│   ├── POS.OrderService/      # Order management API
│   │   ├── Program.cs         # Includes cross-service HTTP calls
│   │   └── Data/
│   ├── POS.InventoryService/  # Inventory management API
│   │   ├── Program.cs
│   │   └── Data/
│   └── POS.Shared/            # Shared code
│       ├── Models/            # Domain entities
│       └── DTOs/              # Request/Response objects
├── docker-compose.yml         # Production deployment
├── POS.sln                    # Solution file
└── README.md
```

## 🗄️ Sample Data

The application seeds sample data on startup:

**Products:**
- Coffee - Regular (BEV-001) - $2.99
- Sandwich - Ham & Cheese (FOOD-001) - $6.99
- Chips - Potato (SNACK-001) - $1.99

**Inventory:**
- Coffee: 100 units (Shelf A1)
- Sandwich: 25 units (Refrigerator B2)
- Chips: 50 units (Shelf C3)

## 🎓 Learning Objectives

This project helps you understand:

1. **Microservices Communication**: How services call each other via HTTP
2. **Distributed Tracing**: How trace context flows across service boundaries
3. **Observability**: Using metrics, logs, and traces together
4. **Service Discovery**: How Aspire resolves service names to endpoints
5. **Database per Service**: Each microservice owns its data store
6. **OpenTelemetry**: Industry-standard observability framework

## 🐛 Troubleshooting

### Docker Desktop Not Running
```
Error: Unable to connect to Docker
```
**Solution**: Start Docker Desktop before running the project.

### Port Already in Use
```
Error: Address already in use
```
**Solution**: Stop other services using the port or let Aspire assign dynamic ports.

### Database Connection Failed
```
Error: Connection refused to PostgreSQL
```
**Solution**: Wait for PostgreSQL container to be ready (startup includes retry logic).

### Service Discovery Not Working
```
Error: No such host is known
```
**Solution**: Ensure you're running via Aspire AppHost, not individual services.

## 📝 License

MIT License - feel free to use this project for learning and development.

---

**Built with ❤️ using .NET Aspire v13**
