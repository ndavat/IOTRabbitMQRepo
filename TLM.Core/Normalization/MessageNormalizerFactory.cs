using System;
using System.Collections.Generic;
using System.Linq;
using TLM.Core.Models;

namespace TLM.Core.Normalization
{
    /// <summary>
    /// Factory for creating message normalizers
    /// </summary>
    public class MessageNormalizerFactory
    {
        private readonly List<IMessageNormalizer> _normalizers;

        public MessageNormalizerFactory()
        {
            _normalizers = new List<IMessageNormalizer>
            {
                new JsonMessageNormalizer(),
                new AvroMessageNormalizer()
            };
        }

        /// <summary>
        /// Register a custom normalizer
        /// </summary>
        /// <param name="normalizer">The normalizer to register</param>
        public void RegisterNormalizer(IMessageNormalizer normalizer)
        {
            if (normalizer == null)
                throw new ArgumentNullException(nameof(normalizer));

            // Remove existing normalizer for the same format if any
            _normalizers.RemoveAll(n => n.SupportedFormat == normalizer.SupportedFormat);
            _normalizers.Add(normalizer);
        }

        /// <summary>
        /// Get a normalizer that can handle the given envelope
        /// </summary>
        /// <param name="envelope">The envelope to process</param>
        /// <returns>A suitable normalizer or null if none found</returns>
        public IMessageNormalizer? GetNormalizer(IoTHubEnvelope envelope)
        {
            return _normalizers.FirstOrDefault(n => n.CanNormalize(envelope));
        }

        /// <summary>
        /// Get a normalizer for a specific format
        /// </summary>
        /// <param name="format">The message format</param>
        /// <returns>A normalizer for the format or null if none registered</returns>
        public IMessageNormalizer? GetNormalizer(MessageFormat format)
        {
            return _normalizers.FirstOrDefault(n => n.SupportedFormat == format);
        }

        /// <summary>
        /// Get all registered normalizers
        /// </summary>
        /// <returns>List of all registered normalizers</returns>
        public IReadOnlyList<IMessageNormalizer> GetAllNormalizers()
        {
            return _normalizers.AsReadOnly();
        }

        /// <summary>
        /// Check if a normalizer is registered for a specific format
        /// </summary>
        /// <param name="format">The message format</param>
        /// <returns>True if a normalizer is registered, false otherwise</returns>
        public bool HasNormalizer(MessageFormat format)
        {
            return _normalizers.Any(n => n.SupportedFormat == format);
        }
    }
}
