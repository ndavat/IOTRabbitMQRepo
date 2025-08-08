using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace TLM.Core.Services
{
    /// <summary>
    /// Manages a pool of RabbitMQ connections for improved performance and reliability
    /// </summary>
    public class RabbitConnectionPool : IDisposable
    {
        private readonly RabbitOptions _options;
        private readonly ConnectionFactory _connectionFactory;
        private readonly ConcurrentBag<PooledConnection> _connections;
        private readonly SemaphoreSlim _connectionSemaphore;
        private readonly int _maxConnections;
        private int _currentConnections;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the RabbitConnectionPool class
        /// </summary>
        /// <param name="options">RabbitMQ configuration options</param>
        /// <param name="maxConnections">Maximum number of connections in the pool</param>
        public RabbitConnectionPool(IOptions<RabbitOptions> options, int maxConnections = 5)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _maxConnections = maxConnections;
            _connections = new ConcurrentBag<PooledConnection>();
            _connectionSemaphore = new SemaphoreSlim(_maxConnections, _maxConnections);
            _currentConnections = 0;

            _connectionFactory = new ConnectionFactory
            {
                Uri = new Uri(_options.ConnectionString),
                AutomaticRecoveryEnabled = _options.AutomaticRecoveryEnabled,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(_options.NetworkRecoveryIntervalSeconds),
                RequestedHeartbeat = TimeSpan.FromSeconds(_options.HeartbeatSeconds),
                RequestedConnectionTimeout = TimeSpan.FromSeconds(_options.ConnectionTimeoutSeconds),
                DispatchConsumersAsync = true
            };
        }

        /// <summary>
        /// Gets a connection from the pool
        /// </summary>
        /// <returns>A pooled connection</returns>
        public async Task<PooledConnection> GetConnectionAsync()
        {
            await _connectionSemaphore.WaitAsync();

            try
            {
                // Try to get an existing connection from the pool
                while (_connections.TryTake(out var pooledConnection))
                {
                    if (pooledConnection.Connection.IsOpen && pooledConnection.Channel.IsOpen)
                    {
                        return pooledConnection;
                    }
                    else
                    {
                        // Dispose of the broken connection
                        pooledConnection.Dispose();
                        Interlocked.Decrement(ref _currentConnections);
                    }
                }

                // Create a new connection if we haven't reached the maximum
                if (_currentConnections < _maxConnections)
                {
                    var connection = _connectionFactory.CreateConnection();
                    var channel = connection.CreateModel();
                    
                    // Setup topology for this channel
                    SetupTopology(channel);
                    
                    Interlocked.Increment(ref _currentConnections);
                    
                    return new PooledConnection(connection, channel, this);
                }

                // This shouldn't happen due to semaphore, but as a safety measure
                throw new InvalidOperationException("Unable to obtain a connection from the pool");
            }
            finally
            {
                _connectionSemaphore.Release();
            }
        }

        /// <summary>
        /// Returns a connection to the pool
        /// </summary>
        /// <param name="pooledConnection">The connection to return</param>
        internal void ReturnConnection(PooledConnection pooledConnection)
        {
            if (_disposed || pooledConnection == null)
                return;

            if (pooledConnection.Connection.IsOpen && pooledConnection.Channel.IsOpen)
            {
                _connections.Add(pooledConnection);
            }
            else
            {
                pooledConnection.Dispose();
                Interlocked.Decrement(ref _currentConnections);
            }
        }

        /// <summary>
        /// Sets up the RabbitMQ topology for a channel
        /// </summary>
        private void SetupTopology(IModel channel)
        {
            // Declare exchange
            channel.ExchangeDeclare(
                exchange: _options.ExchangeName,
                type: _options.ExchangeType,
                durable: _options.DurableExchange,
                autoDelete: _options.AutoDeleteExchange,
                arguments: null);

            // Declare queue
            channel.QueueDeclare(
                queue: _options.QueueName,
                durable: _options.DurableQueue,
                exclusive: _options.ExclusiveQueue,
                autoDelete: _options.AutoDeleteQueue,
                arguments: null);

            // Bind queue to exchange
            channel.QueueBind(
                queue: _options.QueueName,
                exchange: _options.ExchangeName,
                routingKey: _options.RoutingKey);

            // Set QoS
            channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
        }

        /// <summary>
        /// Disposes all connections in the pool
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes the connection pool resources
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                try
                {
                    while (_connections.TryTake(out var connection))
                    {
                        connection.Dispose();
                    }

                    _connectionSemaphore?.Dispose();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during connection pool disposal: {ex.Message}");
                }
            }

            _disposed = true;
        }

        /// <summary>
        /// Represents a pooled connection
        /// </summary>
        public class PooledConnection : IDisposable
        {
            private readonly RabbitConnectionPool _pool;
            private bool _disposed;
            private bool _returned;

            /// <summary>
            /// Gets the RabbitMQ connection
            /// </summary>
            public IConnection Connection { get; }

            /// <summary>
            /// Gets the RabbitMQ channel
            /// </summary>
            public IModel Channel { get; }

            /// <summary>
            /// Initializes a new instance of the PooledConnection class
            /// </summary>
            internal PooledConnection(IConnection connection, IModel channel, RabbitConnectionPool pool)
            {
                Connection = connection;
                Channel = channel;
                _pool = pool;
            }

            /// <summary>
            /// Returns the connection to the pool
            /// </summary>
            public void Return()
            {
                if (!_returned && !_disposed)
                {
                    _returned = true;
                    _pool.ReturnConnection(this);
                }
            }

            /// <summary>
            /// Disposes the connection
            /// </summary>
            public void Dispose()
            {
                Dispose(true);
                GC.SuppressFinalize(this);
            }

            /// <summary>
            /// Disposes the connection resources
            /// </summary>
            protected virtual void Dispose(bool disposing)
            {
                if (_disposed)
                    return;

                if (disposing)
                {
                    try
                    {
                        Channel?.Close();
                        Channel?.Dispose();
                        Connection?.Close();
                        Connection?.Dispose();
                    }
                    catch
                    {
                        // Ignore disposal errors
                    }
                }

                _disposed = true;
            }
        }
    }
}
