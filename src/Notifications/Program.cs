using Notifications.Messaging;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<NotificationsConsumer>();

var host = builder.Build();
host.Run();
