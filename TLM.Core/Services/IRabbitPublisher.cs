using System.Threading;
using System.Threading.Tasks;
using TLM.Core.Models;

namespace TLM.Core.Services
{
    /// <summary>
    /// Interface for publishing messages to RabbitMQ
    /// </summary>
    public interface IRabbitPublisher
    {
        /// <summary>
        /// Publishes a normalized message to RabbitMQ
        /// </summary>
        /// <param name="message">The normalized message to publish</param>
        /// <param name="cancellationToken">Cancellation token to cancel the operation</param>
        /// <returns>Task representing the asynchronous operation</returns>
        Task PublishAsync(NormalizedMessage message, CancellationToken cancellationToken = default);

        /// <summary>
        /// Publishes a normalized message to RabbitMQ with a specific routing key
        /// </summary>
        /// <param name="message">The normalized message to publish</param>
        /// <param name="routingKey">The routing key to use for this message</param>
        /// <param name="cancellationToken">Cancellation token to cancel the operation</param>
        /// <returns>Task representing the asynchronous operation</returns>
        Task PublishAsync(NormalizedMessage message, string routingKey, CancellationToken cancellationToken = default);

        /// <summary>
        /// Publishes multiple normalized messages to RabbitMQ in a batch
        /// </summary>
        /// <param name="messages">The collection of normalized messages to publish</param>
        /// <param name="cancellationToken">Cancellation token to cancel the operation</param>
        /// <returns>Task representing the asynchronous operation</returns>
        Task PublishBatchAsync(IEnumerable<NormalizedMessage> messages, CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks if the RabbitMQ connection is healthy
        /// </summary>
        /// <returns>True if the connection is healthy, false otherwise</returns>
        Task<bool> IsHealthyAsync();
    }
}
