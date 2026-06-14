using Contracts;
using Orders.Messaging;
using Orders.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapPost("/orders", async (Order order) =>
{
    order.Id = Guid.NewGuid();
    order.CreatedAt = DateTime.UtcNow;

    await using var publisher = await OrderPublisher.CreateAsync(
        builder.Configuration["RabbitMQ:Host"] ?? "localhost"
    );

    var message = new OrderCreated(
        order.Id,
        order.ProductId,
        order.Quantity,
        order.TotalPrice,
        order.CreatedAt
    );

    await publisher.PublishAsync(message);

    return Results.Created($"/orders/{order.Id}", order);
});

app.UseHttpsRedirection();

app.Run();