using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TLM.Core.Models;
using Microsoft.Extensions.Logging;

namespace TLM.Core.Normalization
{
    /// <summary>
    /// Composite normalizer that attempts to normalize messages using multiple normalizers
    /// </summary>
    public class CompositeNormalizer : IMessageNormalizer
    {
        private readonly List<IMessageNormalizer> _normalizers;
        private readonly ILogger<CompositeNormalizer>? _logger;

        public CompositeNormalizer(ILogger<CompositeNormalizer>? logger = null)
        {
            _logger = logger;
            _normalizers = new List<IMessageNormalizer>
            {
                // Try Avro first as it's more structured
                new AvroMessageNormalizer(),
                // Fall back to JSON if Avro fails
                new JsonMessageNormalizer()
            };
        }

        public CompositeNormalizer(IEnumerable<IMessageNormalizer> normalizers, ILogger<CompositeNormalizer>? logger = null)
        {
            _logger = logger;
            _normalizers = normalizers?.ToList() ?? throw new ArgumentNullException(nameof(normalizers));
            
            if (!_normalizers.Any())
                throw new ArgumentException("At least one normalizer must be provided", nameof(normalizers));
        }

        public MessageFormat SupportedFormat => MessageFormat.Unknown;

        public bool CanNormalize(IoTHubEnvelope envelope)
        {
            return _normalizers.Any(n => n.CanNormalize(envelope));
        }

        public async Task<NormalizedMessage> NormalizeAsync(IoTHubEnvelope envelope)
        {
            foreach (var normalizer in _normalizers)
            {
                try
                {
                    if (normalizer.CanNormalize(envelope))
                    {
                        _logger?.LogDebug("Attempting normalization with {Normalizer} for format {Format}", 
                            normalizer.GetType().Name, normalizer.SupportedFormat);
                        
                        var result = await normalizer.NormalizeAsync(envelope);
                        
                        _logger?.LogInformation("Successfully normalized message with {Normalizer}", 
                            normalizer.GetType().Name);
                        
                        return result;
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Failed to normalize with {Normalizer}", normalizer.GetType().Name);
                    // Continue to next normalizer
                }
            }

            throw new InvalidOperationException("No suitable normalizer found for the message");
        }

        public bool Validate(IoTHubEnvelope envelope)
        {
            var normalizer = _normalizers.FirstOrDefault(n => n.CanNormalize(envelope));
            return normalizer?.Validate(envelope) ?? false;
        }

        /// <summary>
        /// Normalize raw bytes from IoT Hub Event Hub trigger
        /// </summary>
        /// <param name="body">Raw message bytes</param>
        /// <returns>Normalized message</returns>
        public NormalizedMessage Normalize(byte[] body)
        {
            if (body == null || body.Length == 0)
                throw new ArgumentException("Message body cannot be null or empty", nameof(body));

            // Create an envelope from the raw bytes
            var envelope = new IoTHubEnvelope
            {
                Body = body,
                ContentType = TryDetectContentType(body),
                ContentEncoding = "UTF-8",
                DeviceId = "unknown", // Will be overridden by normalizer if present in payload
                EnqueuedTimeUtc = DateTime.UtcNow
            };

            // Use async method synchronously (not ideal but maintains compatibility)
            return NormalizeAsync(envelope).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Asynchronously normalize raw bytes from IoT Hub Event Hub trigger
        /// </summary>
        /// <param name="body">Raw message bytes</param>
        /// <returns>Normalized message</returns>
        public async Task<NormalizedMessage> NormalizeAsync(byte[] body)
        {
            if (body == null || body.Length == 0)
                throw new ArgumentException("Message body cannot be null or empty", nameof(body));

            // Create an envelope from the raw bytes
            var envelope = new IoTHubEnvelope
            {
                Body = body,
                ContentType = TryDetectContentType(body),
                ContentEncoding = "UTF-8",
                DeviceId = "unknown", // Will be overridden by normalizer if present in payload
                EnqueuedTimeUtc = DateTime.UtcNow
            };

            return await NormalizeAsync(envelope);
        }

        private string TryDetectContentType(byte[] body)
        {
            // Try to detect if it's JSON by looking for common JSON characters
            if (body.Length > 0)
            {
                // Check for JSON object or array start
                var firstChar = (char)body[0];
                if (firstChar == '{' || firstChar == '[')
                {
                    return "application/json";
                }

                // Check for UTF-8 BOM followed by JSON
                if (body.Length >= 3 && body[0] == 0xEF && body[1] == 0xBB && body[2] == 0xBF)
                {
                    if (body.Length > 3)
                    {
                        var afterBom = (char)body[3];
                        if (afterBom == '{' || afterBom == '[')
                        {
                            return "application/json";
                        }
                    }
                }

                // Avro files typically start with "Obj" followed by version byte
                if (body.Length >= 4 && body[0] == 'O' && body[1] == 'b' && body[2] == 'j')
                {
                    return "application/avro";
                }
            }

            // Default to binary if we can't detect
            return "application/octet-stream";
        }

        /// <summary>
        /// Register a custom normalizer
        /// </summary>
        /// <param name="normalizer">The normalizer to add</param>
        public void RegisterNormalizer(IMessageNormalizer normalizer)
        {
            if (normalizer == null)
                throw new ArgumentNullException(nameof(normalizer));

            // Add to beginning to give custom normalizers priority
            _normalizers.Insert(0, normalizer);
            
            _logger?.LogInformation("Registered custom normalizer {Normalizer} for format {Format}", 
                normalizer.GetType().Name, normalizer.SupportedFormat);
        }
    }
}
