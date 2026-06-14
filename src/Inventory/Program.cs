using Inventory.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHostedService<InventoryConsumer>();

var app = builder.Build();
app.Run();
