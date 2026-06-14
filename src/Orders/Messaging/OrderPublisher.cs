using System.Text;
using System.Text.Json;
using Contracts;
using RabbitMQ.Client;

namespace Orders.Messaging;

public class OrderPublisher(IConnection connection, IChannel channel) : IAsyncDisposable
{
    private const string ExchangeName = "orders";

    public static async Task<OrderPublisher> CreateAsync(string hostName)
    {
        var factory = new ConnectionFactory { HostName = hostName };
        var connection = await factory.CreateConnectionAsync();
        var channel = await connection.CreateChannelAsync();

        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Fanout,
            durable: true
        );

        return new OrderPublisher(connection, channel);
    }

    public async Task PublishAsync(OrderCreated orderCreated)
    {
        var json = JsonSerializer.Serialize(orderCreated);
        var body = Encoding.UTF8.GetBytes(json);

        await channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: string.Empty,
            body: body
        );
    }

    public async ValueTask DisposeAsync()
    {
        await channel.DisposeAsync();
        await connection.DisposeAsync();
    }
}