using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Configuration;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Serialization;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Subscription;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.Extensions.DistributedMessage4RabbitMQ.Consumption;

public class DistributedEventHandler
{
    protected IServiceProvider ServiceProvider { get; }
    protected ILogger Logger => ServiceProvider.GetRequiredService<ILogger<DistributedEventHandler>>();
    protected ISubscriptionService SubscriptionService => ServiceProvider.GetRequiredService<ISubscriptionService>();
    protected IMessageSerializer MessageSerializer => ServiceProvider.GetRequiredService<IMessageSerializer>();
    protected RetryHandler RetryHandle => ServiceProvider.GetRequiredService<RetryHandler>();
    public DistributedEventHandler(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }
    public virtual async Task HandleAsync(IModel channel, BasicDeliverEventArgs eventArgs, CancellationToken cancellationToken)
    {
        var receivedMessage = Encoding.UTF8.GetString(eventArgs.Body.Span);
        Logger.LogInformation("Received event message: {@ReceivedMessage}.", receivedMessage);
        if (string.IsNullOrEmpty(receivedMessage))
            return;
        var messageTypes = SubscriptionService.GetMessageTypes(eventArgs.RoutingKey);
        if (messageTypes == null)
            return;
        bool isHandled = false;
        foreach (var messageType in messageTypes)
        {
            try
            {
                await HandleMessage(messageType, eventArgs, receivedMessage, cancellationToken);
                isHandled = true;
            }
            catch (Exception ex)
            {
                isHandled = false;
                Logger.LogError(ex, "An error occurred while processing the message of type {@MessageType}.", messageType.FullName);
                await RetryHandle.HandleAsync(channel, eventArgs, messageType);
            }
        }
        if (isHandled)
            channel.BasicAck(eventArgs.DeliveryTag, false);
    }
    protected virtual async Task HandleMessage(Type messageType, BasicDeliverEventArgs eventArgs, string receivedMessage, CancellationToken cancellationToken)
    {
        object? eventData = MessageSerializer.Deserialize(receivedMessage, messageType);
        if (eventData == null)
            return;
        if (typeof(IDistributedEvent).IsAssignableFrom(messageType))
        {
            var eventHandlerType = typeof(IDistributedEventHandler<>).MakeGenericType(messageType);
            var eventHandlers = ServiceProvider.GetServices(eventHandlerType);
            if (eventHandlers != null)
            {
                foreach (var eventHandler in eventHandlers)
                {
                    await ((dynamic)eventHandler!).HandleAsync((dynamic)eventData, cancellationToken);
                }
            }
        }
        else if (messageType != null)
        {
            var eventWrapperType = typeof(DistributedEventWrapper<>).MakeGenericType(messageType);
            var eventHandlerType = typeof(IDistributedEventHandler<>).MakeGenericType(eventWrapperType);
            var eventHandlers = ServiceProvider.GetServices(eventHandlerType);
            if (eventHandlers != null)
            {
                var eventWrapper = Activator.CreateInstance(eventWrapperType, eventData);
                foreach (var eventHandler in eventHandlers)
                {
                    await ((dynamic)eventHandler!).HandleAsync((dynamic)eventWrapper!, cancellationToken);
                }
            }
        }
    }
}
