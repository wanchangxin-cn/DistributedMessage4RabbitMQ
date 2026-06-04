using Microsoft.Extensions.DistributedMessage4RabbitMQ;
using DistributedMessage4RabbitMQ.Shared;

namespace DistributedMessage4RabbitMQ.Consumer
{
    public class HelloMessageHandler : IDistributedEventHandler<HelloMessage>
    {
        public async Task HandleAsync(HelloMessage eventData, CancellationToken cancellationToken = default)
        {
            Console.WriteLine(eventData.Message);
            await Task.CompletedTask;
        }
    }
}
