using DistributedMessage4RabbitMQ.Shared;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DistributedMessage4RabbitMQ.Serialization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace DistributedMessage4RabbitMQ.Consumer;

internal class Program
{
    static void Main(string[] args)
    {

        var builder = new HostBuilder()
           .ConfigureHostConfiguration(configure =>
           {
               configure.SetBasePath(Directory.GetCurrentDirectory())
               .AddJsonFile("appsettings.json");
           })
           .ConfigureServices((context, services) =>
           {
               services.AddLogging(logging =>
               {
                   logging.AddConsole(c => c.TimestampFormat = "[yyyy-MM-dd HH:mm:ss]");
               });
               services.AddDistributedMessage4RabbitMQ(configure =>
               {
                   configure.HostName = "127.0.0.1";
                   configure.VirtualHost = "/";
                   configure.Port = 5672;
                   configure.UserName = "admin";
                   configure.Password = "admin";
                   configure.PrefetchCount = 1;
                   configure.RoutingKeyPrefix = $"*.*.";
                   configure.ExchangeOptions.Name = "MyExchange";
                   configure.ExchangeOptions.ExchangeType = "topic";
                   configure.ExchangeOptions.Durable = true;
                   configure.QueueOptions.Durable = true;
               },
               Assembly.GetExecutingAssembly());
               services.Replace(new ServiceDescriptor(typeof(IMessageSerializer), typeof(CustomJsonMessageSerializer), ServiceLifetime.Transient));
           });

        var app = builder.Build();
        app.Run();
    }
}