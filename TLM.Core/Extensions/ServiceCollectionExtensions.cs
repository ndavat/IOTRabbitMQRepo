using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TLM.Core.Services;

namespace TLM.Core.Extensions
{
    /// <summary>
    /// Extension methods for IServiceCollection to register TLM.Core services
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds the RabbitMQ publisher service to the dependency injection container
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="useConnectionPool">Whether to use connection pooling (recommended for high throughput)</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddRabbitPublisher(this IServiceCollection services, bool useConnectionPool = true)
        {
            // Register RabbitPublisher as singleton to maintain connection pool
            if (useConnectionPool)
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisherWithPool>();
            }
            else
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisher>();
            }
            
            return services;
        }

        /// <summary>
        /// Adds the RabbitMQ publisher service with configuration to the dependency injection container
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="configuration">The configuration section containing RabbitMQ settings</param>
        /// <param name="useConnectionPool">Whether to use connection pooling (recommended for high throughput)</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddRabbitPublisher(this IServiceCollection services, IConfiguration configuration, bool useConnectionPool = true)
        {
            // Configure RabbitOptions from configuration
            services.Configure<RabbitOptions>(configuration);
            
            // Register RabbitPublisher as singleton
            if (useConnectionPool)
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisherWithPool>();
            }
            else
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisher>();
            }
            
            return services;
        }

        /// <summary>
        /// Adds the RabbitMQ publisher service with custom options configuration
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="configureOptions">Action to configure RabbitOptions</param>
        /// <param name="useConnectionPool">Whether to use connection pooling (recommended for high throughput)</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddRabbitPublisher(this IServiceCollection services, Action<RabbitOptions> configureOptions, bool useConnectionPool = true)
        {
            if (configureOptions == null)
                throw new ArgumentNullException(nameof(configureOptions));

            // Configure RabbitOptions
            services.Configure(configureOptions);
            
            // Register RabbitPublisher as singleton
            if (useConnectionPool)
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisherWithPool>();
            }
            else
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisher>();
            }
            
            return services;
        }

        /// <summary>
        /// Adds the RabbitMQ publisher service with configuration section name
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="configuration">The application configuration</param>
        /// <param name="sectionName">The name of the configuration section containing RabbitMQ settings</param>
        /// <param name="useConnectionPool">Whether to use connection pooling (recommended for high throughput)</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddRabbitPublisher(this IServiceCollection services, IConfiguration configuration, string sectionName, bool useConnectionPool = true)
        {
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));
            
            if (string.IsNullOrEmpty(sectionName))
                throw new ArgumentException("Section name cannot be null or empty", nameof(sectionName));

            // Configure RabbitOptions from named configuration section
            services.Configure<RabbitOptions>(configuration.GetSection(sectionName));
            
            // Register RabbitPublisher as singleton
            if (useConnectionPool)
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisherWithPool>();
            }
            else
            {
                services.AddSingleton<IRabbitPublisher, RabbitPublisher>();
            }
            
            // Add health check for RabbitMQ
            services.AddHealthChecks()
                .AddCheck<RabbitHealthCheck>("rabbitmq", tags: new[] { "rabbitmq", "messaging" });
            
            return services;
        }

        /// <summary>
        /// Adds all TLM.Core services to the dependency injection container
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="configuration">The application configuration</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddTlmCore(this IServiceCollection services, IConfiguration configuration)
        {
            // Add RabbitMQ publisher with configuration from "RabbitMQ" section
            services.AddRabbitPublisher(configuration, "RabbitMQ");
            
            // Future services can be added here
            
            return services;
        }
    }
}
