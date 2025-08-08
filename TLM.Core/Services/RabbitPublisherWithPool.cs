using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using TLM.Core.Models;

namespace TLM.Core.Services
{
    /// <summary>
    /// Implementation of IRabbitPublisher using connection pooling for better performance
    /// </summary>
    public class RabbitPublisherWithPool : IRabbitPublisher, IDisposable
    {
        private readonly RabbitOptions _options;
        private readonly RabbitConnectionPool _connectionPool;
        private readonly AsyncRetryPolicy _retryPolicy;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the RabbitPublisherWithPool class
        /// </summary>
        /// <param name="options">RabbitMQ configuration options</param>
        public RabbitPublisherWithPool(IOptions<RabbitOptions> options)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            
            // Create connection pool
            _connectionPool = new RabbitConnectionPool(options, maxConnections: 5);
            
            // Configure retry policy with exponential backoff
            _retryPolicy = CreateRetryPolicy();
        }

        /// <summary>
        /// Creates the Polly retry policy with exponential backoff
        /// </summary>
        private AsyncRetryPolicy CreateRetryPolicy()
        {
            return Policy
                .Handle<BrokerUnreachableException>()
                .Or<AlreadyClosedException>()
                .Or<OperationInterruptedException>()
                .Or<TimeoutException>()
                .Or<InvalidOperationException>()
                .WaitAndRetryAsync(
                    retryCount: _options.MaxRetryAttempts,
                    sleepDurationProvider: retryAttempt =>
                    {
                        var delay = Math.Min(
                            _options.InitialRetryDelayMs * Math.Pow(2, retryAttempt - 1),
                            _options.MaxRetryDelayMs);
                        return TimeSpan.FromMilliseconds(delay);
                    },
                    onRetry: (exception, timeSpan, retryCount, context) =>
                    {
                        var message = context.ContainsKey("message") ? context["message"] : "unknown";
                        Console.WriteLine($"Retry {retryCount} after {timeSpan}ms for message {message}: {exception.Message}");
                    });
        }

        /// <inheritdoc/>
        public async Task PublishAsync(NormalizedMessage message, CancellationToken cancellationToken = default)
        {
            await PublishAsync(message, _options.RoutingKey, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task PublishAsync(NormalizedMessage message, string routingKey, CancellationToken cancellationToken = default)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            if (string.IsNullOrEmpty(routingKey))
                routingKey = _options.RoutingKey;

            var context = new Context { ["message"] = message.MessageId };

            await _retryPolicy.ExecuteAsync(async (ctx, ct) =>
            {
                await PublishMessageInternalAsync(message, routingKey, ct);
            }, context, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task PublishBatchAsync(IEnumerable<NormalizedMessage> messages, CancellationToken cancellationToken = default)
        {
            if (messages == null)
                throw new ArgumentNullException(nameof(messages));

            // Use parallel processing with connection pool for better performance
            var parallelOptions = new ParallelOptions
            {
                CancellationToken = cancellationToken,
                MaxDegreeOfParallelism = 5 // Match the connection pool size
            };

            await Parallel.ForEachAsync(messages, parallelOptions, async (message, ct) =>
            {
                await PublishAsync(message, ct);
            });
        }

        /// <summary>
        /// Internal method to publish a message to RabbitMQ using a pooled connection
        /// </summary>
        private async Task PublishMessageInternalAsync(NormalizedMessage message, string routingKey, CancellationToken cancellationToken)
        {
            RabbitConnectionPool.PooledConnection? pooledConnection = null;
            
            try
            {
                // Get a connection from the pool
                pooledConnection = await _connectionPool.GetConnectionAsync();
                
                // Serialize message to JSON
                var json = JsonSerializer.Serialize(message, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = false
                });
                
                var body = Encoding.UTF8.GetBytes(json);

                // Create basic properties
                var properties = pooledConnection.Channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.ContentEncoding = "utf-8";
                properties.Persistent = _options.PersistentMessages;
                properties.MessageId = message.MessageId;
                properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                properties.Headers = new Dictionary<string, object>
                {
                    ["deviceId"] = message.DeviceId,
                    ["deviceType"] = message.DeviceType,
                    ["originalFormat"] = message.OriginalFormat,
                    ["schemaVersion"] = message.SchemaVersion
                };

                // Set correlation ID if available
                if (!string.IsNullOrEmpty(message.CorrelationId))
                    properties.CorrelationId = message.CorrelationId;

                // Set priority if configured
                if (_options.MessagePriority.HasValue)
                    properties.Priority = _options.MessagePriority.Value;

                // Set TTL if configured
                if (_options.MessageTtlMs.HasValue)
                    properties.Expiration = _options.MessageTtlMs.Value.ToString();

                // Check if channel is still open
                if (!pooledConnection.Channel.IsOpen)
                {
                    throw new InvalidOperationException("RabbitMQ channel is closed");
                }

                // Publish message
                await Task.Run(() =>
                {
                    pooledConnection.Channel.BasicPublish(
                        exchange: _options.ExchangeName,
                        routingKey: routingKey,
                        mandatory: false,
                        basicProperties: properties,
                        body: body);
                }, cancellationToken);
            }
            finally
            {
                // Return the connection to the pool
                pooledConnection?.Return();
            }
        }

        /// <inheritdoc/>
        public async Task<bool> IsHealthyAsync()
        {
            RabbitConnectionPool.PooledConnection? pooledConnection = null;
            
            try
            {
                pooledConnection = await _connectionPool.GetConnectionAsync();
                return pooledConnection.Connection?.IsOpen == true && pooledConnection.Channel?.IsOpen == true;
            }
            catch
            {
                return false;
            }
            finally
            {
                pooledConnection?.Return();
            }
        }

        /// <summary>
        /// Disposes the RabbitMQ connection pool
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes the RabbitMQ resources
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                try
                {
                    _connectionPool?.Dispose();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during RabbitPublisherWithPool disposal: {ex.Message}");
                }
            }

            _disposed = true;
        }
    }
}
