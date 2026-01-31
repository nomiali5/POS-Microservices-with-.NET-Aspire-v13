var builder = DistributedApplication.CreateBuilder(args);

// Add PostgreSQL server with persistent volume for data
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("pos-postgres-data")
    .WithPgAdmin();

// Add databases for each service
var productDb = postgres.AddDatabase("productdb");
var orderDb = postgres.AddDatabase("orderdb");
var inventoryDb = postgres.AddDatabase("inventorydb");

// Add ProductService
var productService = builder.AddProject<Projects.POS_ProductService>("productservice")
    .WithReference(productDb)
    .WaitFor(productDb);

// Add InventoryService  
var inventoryService = builder.AddProject<Projects.POS_InventoryService>("inventoryservice")
    .WithReference(inventoryDb)
    .WaitFor(inventoryDb);

// Add OrderService with references to other services for inter-service communication
var orderService = builder.AddProject<Projects.POS_OrderService>("orderservice")
    .WithReference(orderDb)
    .WithReference(productService)
    .WithReference(inventoryService)
    .WaitFor(orderDb)
    .WaitFor(productService)
    .WaitFor(inventoryService);

builder.Build().Run();
