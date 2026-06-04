using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Configuration;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Contracts;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Subscription;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Microsoft.Extensions.DistributedMessage4RabbitMQ.Consumption;

public class QueueInitializer
{
    private readonly List<string> _queueNames = new();
    protected IServiceProvider ServiceProvider { get; }
    protected ISubscriptionService SubscriptionService => ServiceProvider.GetRequiredService<ISubscriptionService>();
    protected ExchangeDeclareProvider ExchangeDeclareValueProvider => ServiceProvider.GetRequiredService<ExchangeDeclareProvider>();
    protected QueueDeclareProvider QueueDeclareValueProvider => ServiceProvider.GetRequiredService<QueueDeclareProvider>();
    protected QueueBindProvider QueueBindValueProvider => ServiceProvider.GetRequiredService<QueueBindProvider>();
    protected ILogger Logger => ServiceProvider.GetRequiredService<ILogger<QueueInitializer>>();
    public QueueInitializer(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public virtual void BuildQueues(IModel channel)
    {
        var messageTypes = SubscriptionService.GetAllMessageTypes();
        if (messageTypes?.Count > 0)
        {
            foreach (var messageType in messageTypes)
            {
                try
                {
                    BuildQueue(channel, messageType);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "An exception occurred while creating a queue for message type '{@MessageType}':{@ErrorMessage}", messageType, ex.Message);
                }
            }
        }
    }

    protected virtual void BuildDeadLetter(IModel channel, Type messageType, ref string? deadLetterExchange, ref string? deadLetterRoutingKey)
    {
        var deadLetterAttribute = messageType.GetCustomAttribute<DeadLetterAttribute>();
        if (deadLetterAttribute == null)
            return;
        var deadLetterMessageType = deadLetterAttribute.MessageType;
        BuildQueue(channel, deadLetterMessageType, false);
        var queueBind = QueueBindValueProvider.GetValue(deadLetterMessageType);
        deadLetterExchange = queueBind.ExchangeName;
        deadLetterRoutingKey = queueBind.RoutingKey;
    }

    protected virtual void BuildQueue(IModel channel, Type messageType, bool isConsume = true)
    {
        var exchangeDeclare = ExchangeDeclareValueProvider.GetValue(messageType);
        var queueDeclare = QueueDeclareValueProvider.GetValue(messageType);
        var queueBind = QueueBindValueProvider.GetValue(messageType);

        string? deadLetterExchange = null, deadLetterRoutingKey = null;
        BuildDeadLetter(channel, messageType, ref deadLetterExchange, ref deadLetterRoutingKey);

        queueDeclare.Arguments ??= new Dictionary<string, object?>();
        if (!string.IsNullOrEmpty(deadLetterExchange))
            queueDeclare.Arguments["x-dead-letter-exchange"] = deadLetterExchange;
        if (!string.IsNullOrEmpty(deadLetterRoutingKey))
            queueDeclare.Arguments["x-dead-letter-routing-key"] = deadLetterRoutingKey;

        channel.QueueDeclare(queueBind.QueueName, queueDeclare.Durable, queueDeclare.Exclusive, queueDeclare.AutoDelete, queueDeclare.Arguments);
        channel.ExchangeDeclare(queueBind.ExchangeName, exchangeDeclare.ExchangeType, exchangeDeclare.Durable, exchangeDeclare.AutoDelete, exchangeDeclare.Arguments);
        channel.QueueBind(queueBind.QueueName, queueBind.ExchangeName, queueBind.RoutingKey);

        Logger.LogInformation("Binding routing key `{@RoutingKey}` to queue `{@QueueName}`", queueBind.RoutingKey, queueBind.QueueName);

        if (isConsume)
            _queueNames.Add(queueBind.QueueName);
    }
    public virtual IReadOnlyList<string> GetQueueNames() => _queueNames.AsReadOnly();
}
