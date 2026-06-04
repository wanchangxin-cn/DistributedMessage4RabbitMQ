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
/// Represents a service for providing queue binding values.
/// </summary>
public class QueueBindProvider
{
    protected IServiceProvider ServiceProvider { get; }
    protected ExchangeDeclareProvider ExchangeDeclareProvider => ServiceProvider.GetRequiredService<ExchangeDeclareProvider>();
    protected QueueDeclareProvider QueueDeclareProvider => ServiceProvider.GetRequiredService<QueueDeclareProvider>();
    protected RoutingKeyProvider RoutingKeyProvider => ServiceProvider.GetRequiredService<RoutingKeyProvider>(); 
    public QueueBindProvider(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }
    /// <summary>
    /// Retrieves the queue binding value from the message type.
    /// </summary>
    /// <param name="messageType">The message type.</param>
    /// <returns></returns>
    public virtual QueueBind GetValue([NotNull] Type messageType)
    {
        if (messageType.IsGenericType && messageType.GetGenericTypeDefinition() == typeof(DistributedEventWrapper<>))
            messageType = messageType.GetGenericArguments()[0];

        var exchangeDeclare = ExchangeDeclareProvider.GetValue(messageType);
        var queueDeclare = QueueDeclareProvider.GetValue(messageType);
        var queueBindAttribute = messageType.GetCustomAttribute<QueueBindAttribute>();
        var xArgumentAttributes = messageType.GetCustomAttributes<XArgumentAttribute>().Where(x => x.Type == XArgumentType.QueueBind);
        // 构建路由键，当未设置自定义路由键时，则使用消息类型的完全限定名
        var routingKey = !string.IsNullOrEmpty(queueBindAttribute?.RoutingKey) ? queueBindAttribute.RoutingKey : messageType.FullName!;
        // 检测是否启用路由键前缀，启用时追加前缀
        if (queueBindAttribute?.EnablePrefix ?? true)
            routingKey = RoutingKeyProvider.GetValue(routingKey);
        QueueBind queueBind = new()
        {
            QueueName = (!string.IsNullOrEmpty(queueBindAttribute?.QueueName) ? queueBindAttribute.QueueName : queueDeclare.Name ?? AppConsts.DEFAULT_QUEUE_NAME)!,
            ExchangeName = (!string.IsNullOrEmpty(queueBindAttribute?.ExchangeName) ? queueBindAttribute.ExchangeName : exchangeDeclare.Name ?? AppConsts.DEFAULT_EXCHANGE_NAME)!,
            RoutingKey = routingKey,
            Arguments = new Dictionary<string, object?>()
        };
        if (xArgumentAttributes != null)
        {
            foreach (var xArgument in xArgumentAttributes)
                queueBind.Arguments.TryAdd(xArgument.Key, xArgument.Value);
        }
        return queueBind;
    }
}
