using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TLM.Core.Services
{
    /// <summary>
    /// Health check for RabbitMQ connection
    /// </summary>
    public class RabbitHealthCheck : IHealthCheck
    {
        private readonly IRabbitPublisher _rabbitPublisher;

        /// <summary>
        /// Initializes a new instance of the RabbitHealthCheck class
        /// </summary>
        /// <param name="rabbitPublisher">The RabbitMQ publisher service</param>
        public RabbitHealthCheck(IRabbitPublisher rabbitPublisher)
        {
            _rabbitPublisher = rabbitPublisher ?? throw new ArgumentNullException(nameof(rabbitPublisher));
        }

        /// <summary>
        /// Checks the health of the RabbitMQ connection
        /// </summary>
        /// <param name="context">Health check context</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Health check result</returns>
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var isHealthy = await _rabbitPublisher.IsHealthyAsync();

                if (isHealthy)
                {
                    return HealthCheckResult.Healthy("RabbitMQ connection is healthy");
                }
                else
                {
                    return HealthCheckResult.Unhealthy("RabbitMQ connection is not available");
                }
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy($"RabbitMQ health check failed: {ex.Message}", ex);
            }
        }
    }
}
