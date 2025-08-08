using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using TLM.Core.Models;
using TLM.Core.Normalization;
using Xunit;

namespace TLM.Tests.Normalization
{
    public class AvroMessageNormalizerTests_Simple
    {
        private readonly AvroMessageNormalizer _normalizer;

        public AvroMessageNormalizerTests_Simple()
        {
            _normalizer = new AvroMessageNormalizer();
        }

        [Fact]
        public void SupportedFormat_ShouldReturnAvro()
        {
            // Act & Assert
            _normalizer.SupportedFormat.Should().Be(MessageFormat.Avro);
        }

        [Fact]
        public void CanNormalize_WithAvroContentType_ShouldReturnTrue()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                ContentType = "avro/binary",
                Body = CreateAvroMagicBytes()
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void CanNormalize_WithAvroMagicBytes_ShouldReturnTrue()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = CreateAvroMagicBytes()
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void CanNormalize_WithoutAvroIndicators_ShouldReturnFalse()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Encoding.UTF8.GetBytes("not avro data")
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void CanNormalize_WithNullEnvelope_ShouldReturnFalse()
        {
            // Act
            var result = _normalizer.CanNormalize(null!);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void CanNormalize_WithEmptyBody_ShouldReturnFalse()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Array.Empty<byte>()
            };

            // Act
            var result = _normalizer.CanNormalize(envelope);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task NormalizeAsync_ThrowsException_WhenEnvelopeIsInvalid()
        {
            // Arrange
            var envelope = new IoTHubEnvelope
            {
                Body = Encoding.UTF8.GetBytes("not avro")
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _normalizer.NormalizeAsync(envelope));
        }

        [Fact]
        public void RegisterSchema_ShouldNotThrow()
        {
            // Arrange
            var schemaName = "customTest";
            var schemaJson = @"
            {
                ""type"": ""record"",
                ""name"": ""CustomRecord"",
                ""fields"": [
                    {""name"": ""field1"", ""type"": ""string""}
                ]
            }";

            // Act & Assert
            var act = () => _normalizer.RegisterSchema(schemaName, schemaJson);
            act.Should().NotThrow();
        }

        // Helper methods
        private byte[] CreateAvroMagicBytes()
        {
            return new byte[] { (byte)'O', (byte)'b', (byte)'j', 0x01, 0, 0, 0, 0 };
        }
    }
}
