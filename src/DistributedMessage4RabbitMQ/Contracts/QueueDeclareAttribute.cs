using System;

namespace Microsoft.Extensions.DistributedMessage4RabbitMQ.Contracts;

/// <summary>
/// Represents the attribute for defining a queue.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class QueueDeclareAttribute : Attribute
{
    /// <summary>
    /// The name of the queue.
    /// </summary>
    public string? Name { get; set; }
    /// <summary>
    /// Whether the queue is durable.
    /// </summary>
    public bool? Durable { get; set; }
    /// <summary>
    /// Whether the queue is exclusive.
    /// </summary>
    public bool? Exclusive { get; set; }
    /// <summary>
    /// Whether the queue is automatically deleted.
    /// </summary>
    public bool? AutoDelete { get; set; }
  
    public QueueDeclareAttribute(string name)
    {
        Name = name;
    }
    public QueueDeclareAttribute(string? name, bool durable, bool exclusive, bool autoDelete)
    {
        Name = name;
        Durable = durable;
        Exclusive = exclusive;
        AutoDelete = autoDelete;
    }
}
