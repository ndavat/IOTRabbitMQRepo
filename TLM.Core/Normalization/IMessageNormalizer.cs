using System.Threading.Tasks;
using TLM.Core.Models;

namespace TLM.Core.Normalization
{
    /// <summary>
    /// Interface for message normalization implementations
    /// </summary>
    public interface IMessageNormalizer
    {
        /// <summary>
        /// Gets the message format this normalizer handles
        /// </summary>
        MessageFormat SupportedFormat { get; }

        /// <summary>
        /// Determines if this normalizer can handle the given message
        /// </summary>
        /// <param name="envelope">The IoT Hub envelope containing the message</param>
        /// <returns>True if this normalizer can handle the message, false otherwise</returns>
        bool CanNormalize(IoTHubEnvelope envelope);

        /// <summary>
        /// Normalizes the message from the IoT Hub envelope
        /// </summary>
        /// <param name="envelope">The IoT Hub envelope containing the message</param>
        /// <returns>A normalized message</returns>
        Task<NormalizedMessage> NormalizeAsync(IoTHubEnvelope envelope);

        /// <summary>
        /// Validates the message structure
        /// </summary>
        /// <param name="envelope">The IoT Hub envelope to validate</param>
        /// <returns>True if valid, false otherwise</returns>
        bool Validate(IoTHubEnvelope envelope);
    }
}
