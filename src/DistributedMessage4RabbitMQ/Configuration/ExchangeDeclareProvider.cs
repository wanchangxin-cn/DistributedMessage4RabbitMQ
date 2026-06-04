using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Contracts;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace Microsoft.Extensions.DistributedMessage4RabbitMQ.Configuration;

/// <summary>
/// Represents a service for providing exchange values.
/// </summary>
public class ExchangeDeclareProvider
{
    protected IServiceProvider ServiceProvider { get; }
    protected RabbitMQOptions Options => ServiceProvider.GetRequiredService<IOptions<RabbitMQOptions>>().Value;
    public ExchangeDeclareProvider(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }
    /// <summary>
    /// Retrieves the exchange value from the message type.
    /// </summary>
    /// <param name="messageType">The message type.</param> 
    /// <returns></returns>
    public virtual ExchangeDeclare GetValue([NotNull] Type messageType)
    {
        if (messageType.IsGenericType && messageType.GetGenericTypeDefinition() == typeof(DistributedEventWrapper<>))
            messageType = messageType.GetGenericArguments()[0];

        var exchangeDeclareAttribute = messageType!.GetCustomAttribute<ExchangeDeclareAttribute>();
        var xArgumentAttributes = messageType.GetCustomAttributes<XArgumentAttribute>().Where(x => x.Type == XArgumentType.ExchangeDeclare);
        ExchangeDeclare exchangeDeclare = new()
        {
            Name = !string.IsNullOrEmpty(exchangeDeclareAttribute?.Name) ? exchangeDeclareAttribute.Name : Options.ExchangeOptions.Name ?? AppConsts.DEFAULT_EXCHANGE_NAME,
            ExchangeType = !string.IsNullOrEmpty(exchangeDeclareAttribute?.ExchangeType) ? exchangeDeclareAttribute.ExchangeType : Options.ExchangeOptions.ExchangeType ?? "topic",
            Durable = exchangeDeclareAttribute?.Durable ?? Options.ExchangeOptions.Durable,
            AutoDelete = exchangeDeclareAttribute?.AutoDelete ?? Options.ExchangeOptions.AutoDelete,
            Arguments = new Dictionary<string, object?>()
        };
        if (xArgumentAttributes != null)
        {
            foreach (var xArgument in xArgumentAttributes)
                exchangeDeclare.Arguments.TryAdd(xArgument.Key, xArgument.Value);
        }
        if (Options.ExchangeOptions.Arguments != null)
        {
            foreach (var kv in Options.ExchangeOptions.Arguments)
                exchangeDeclare.Arguments.TryAdd(kv.Key, kv.Value);
            return exchangeDeclare;
        }
        return exchangeDeclare;
    }
}
