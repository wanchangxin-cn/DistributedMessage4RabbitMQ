using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Contracts;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace Microsoft.Extensions.DistributedMessage4RabbitMQ.Configuration;

/// <summary>
/// Represents the service for providing queue definition values.
/// </summary>    
public class QueueDeclareProvider
{
    protected IServiceProvider ServiceProvider { get; }
    protected RabbitMQOptions Options => ServiceProvider.GetRequiredService<IOptions<RabbitMQOptions>>().Value;
    public QueueDeclareProvider(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }
    public virtual QueueDeclare GetValue([NotNull] Type messageType)
    {
        if (messageType.IsGenericType && messageType.GetGenericTypeDefinition() == typeof(DistributedEventWrapper<>))
            messageType = messageType.GetGenericArguments()[0];
        var queueDeclareAttribute = messageType.GetCustomAttribute<QueueDeclareAttribute>();

        QueueDeclare queueDeclare = new()
        {
            Name = !string.IsNullOrEmpty(queueDeclareAttribute?.Name) ? queueDeclareAttribute.Name : Options.QueueOptions.Name ?? AppConsts.DEFAULT_QUEUE_NAME,
            Durable = queueDeclareAttribute?.Durable ?? Options.QueueOptions.Durable,
            Exclusive = queueDeclareAttribute?.Exclusive ?? Options.QueueOptions.Exclusive,
            AutoDelete = queueDeclareAttribute?.AutoDelete ?? Options.QueueOptions.AutoDelete,
            Arguments = []
        };

        var xArgumentAttributes = messageType.GetCustomAttributes<XArgumentAttribute>().Where(x => x.Type == XArgumentType.QueueDeclare);

        if (xArgumentAttributes != null)
        {
            foreach (var xArgument in xArgumentAttributes)
                queueDeclare.Arguments.TryAdd(xArgument.Key, xArgument.Value);
        }
        if (Options.QueueOptions.Arguments != null)
        {
            foreach (var kv in Options.QueueOptions.Arguments)
                queueDeclare.Arguments.TryAdd(kv.Key, kv.Value);
            return queueDeclare;
        }
        return queueDeclare;
    }

}
