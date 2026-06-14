using System.Text;
using System.Text.Json;
using Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notifications.Messaging;

public class NotificationsConsumer(
    ILogger<NotificationsConsumer> logger,
    IConfiguration configuration
    ) : BackgroundService
{
    private readonly string _hostName = configuration["RabbitMQ:Host"] ?? "localhost";
    private IConnection? _connection;
    private IChannel? _channel;
    private const string ExchangeName = "orders";
    private const string QueueName = "notifications";
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory { HostName = _hostName };
                _connection = await factory.CreateConnectionAsync(stoppingToken);
                _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

                await _channel.ExchangeDeclareAsync(
                    exchange: "orders.dlx",
                    type: ExchangeType.Direct,
                    durable: true,
                    cancellationToken: stoppingToken
                );

                await _channel.QueueDeclareAsync(
                    queue: "notifications.dlq",
                    durable: true,
                    exclusive: true,
                    autoDelete: true,
                    cancellationToken: stoppingToken
                );

                await _channel.QueueBindAsync(
                    queue: "notifications.dlq",
                    exchange: "orders.dlx",
                    routingKey: "notifications",
                    cancellationToken: stoppingToken
                );

                await _channel.QueueDeclareAsync(
                    queue: QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: new Dictionary<string, object?>
                    {
                        { "x-dead-letter-exchange", "orders.dlx" },
                        { "x-dead-letter-routing-key", "notifications" }
                    },
                    cancellationToken: stoppingToken
                );

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                        var order = JsonSerializer.Deserialize<OrderCreated>(json)
                            ?? throw new Exception("Invalid message payload");

                        logger.LogInformation(
                                "Notification sent: order {OrderId} confirmed for {Quantity} units of product {ProductId}",
                                order.OrderId,
                                order.Quantity,
                                order.ProductId
                            );

                        await _channel.BasicAckAsync(ea.DeliveryTag, false);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to process message, sending to DLQ");
                        await _channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
                    }
                };

                await _channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Failed to connect to RabbitMQ: {Message}. Retrying in 5s...", ex.Message);
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();

        await base.StopAsync(cancellationToken);
    }
}