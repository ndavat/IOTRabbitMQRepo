using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TLM.Core.Extensions;
using TLM.Core.Normalization;
using TLM.Core.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureAppConfiguration(cfg => cfg
        .AddJsonFile("appsettings.json", optional: true)
        .AddEnvironmentVariables())
    .ConfigureServices((ctx, services) =>
    {
        services.Configure<RabbitOptions>(ctx.Configuration.GetSection("RabbitMQ"));
        services.AddRabbitPublisher();
        services.AddSingleton<IMessageNormalizer, CompositeNormalizer>(); // chooses JSON/Avro
        
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
    })
    .Build();

host.Run();
