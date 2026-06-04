using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Configuration;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Subscription;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.Extensions.DistributedMessage4RabbitMQ.Consumption;

/// <summary>
/// Represents the RabbitMQ background service for subscribing to message processing logic.
/// </summary>
public class RabbitMQBackgroundService : BackgroundService
{
    protected IServiceProvider ServiceProvider { get; }
    protected RabbitMQConnectionProvider ConnectionProvider => ServiceProvider.GetRequiredService<RabbitMQConnectionProvider>();
    protected RabbitMQOptions Options => ServiceProvider.GetRequiredService<IOptions<RabbitMQOptions>>().Value;
    protected ISubscriptionService SubscriptionService => ServiceProvider.GetRequiredService<ISubscriptionService>();
    protected QueueInitializer QueueInitializer => ServiceProvider.GetRequiredService<QueueInitializer>();
    protected DistributedEventHandler DistributedEventHandler => ServiceProvider.GetRequiredService<DistributedEventHandler>();
    protected RpcRequestHandler RpcRequestHandler => ServiceProvider.GetRequiredService<RpcRequestHandler>();
    protected ILogger Logger => ServiceProvider.GetRequiredService<ILogger<RabbitMQBackgroundService>>();
    public RabbitMQBackgroundService(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var channel = await ConnectionProvider.CreateChannelAsync(cancellationToken);
        QueueInitializer.BuildQueues(channel);
        channel.BasicQos(prefetchSize: 0, prefetchCount: Options.PrefetchCount, global: false);
        await RegisterConsumesAsync(channel, QueueInitializer.GetQueueNames(), cancellationToken);
    }

    protected async Task RegisterConsumesAsync(IModel channel, IReadOnlyList<string> queueNames, CancellationToken cancellationToken)
    {
        if (queueNames.Count == 0)
            return;

        foreach (var queueName in queueNames.Distinct())
        {
            var consumer = new EventingBasicConsumer(channel);
            channel.BasicConsume(queueName, autoAck: false, consumer: consumer);

            consumer.Received += async (ch, eventArgs) =>
            {
                var stopwatch = Stopwatch.StartNew();
                try
                {
                    if (SubscriptionService.IsRpcRequest(eventArgs.RoutingKey))
                    {
                        await RpcRequestHandler.HandleAsync(channel, eventArgs, cancellationToken);
                    }
                    else if (SubscriptionService.IsEvent(eventArgs.RoutingKey))
                    {
                        await DistributedEventHandler.HandleAsync(channel, eventArgs, cancellationToken);
                    }
                    else
                    {
                        Logger.LogWarning("Received message with unknown routing key: {@RoutingKey}.", eventArgs.RoutingKey);
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "An error occurred while processing the message with routing key: {@RoutingKey}.", eventArgs.RoutingKey);
                }
                finally
                {
                    stopwatch.Stop();
                    Logger.LogInformation("Processed message with routing key: {@RoutingKey} in {@Elapsed}.", eventArgs.RoutingKey, stopwatch.Elapsed);
                }
            };

            await Task.CompletedTask;
        }
    }
}
