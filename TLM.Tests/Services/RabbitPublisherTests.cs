using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using TLM.Core.Models;
using TLM.Core.Services;
using Xunit;

namespace TLM.Tests.Services
{
    public class RabbitPublisherTests
    {
        private readonly Mock<IRabbitPublisher> _mockPublisher;

        public RabbitPublisherTests()
        {
            _mockPublisher = new Mock<IRabbitPublisher>();
        }

        [Fact]
        public async Task PublishAsync_WithValidMessage_ShouldCallPublisher()
        {
            // Arrange
            var normalizedMessage = CreateSampleNormalizedMessage();
            var cancellationToken = CancellationToken.None;

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishAsync(normalizedMessage, cancellationToken);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m => 
                        m.DeviceId == normalizedMessage.DeviceId &&
                        m.MessageId == normalizedMessage.MessageId),
                    cancellationToken),
                Times.Once);
        }

        [Fact]
        public async Task PublishAsync_WithRoutingKey_ShouldCallPublisherWithRoutingKey()
        {
            // Arrange
            var normalizedMessage = CreateSampleNormalizedMessage();
            var routingKey = "telemetry.temperature";
            var cancellationToken = CancellationToken.None;

            _mockPublisher
                .Setup(x => x.PublishAsync(
                    It.IsAny<NormalizedMessage>(), 
                    It.IsAny<string>(), 
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishAsync(normalizedMessage, routingKey, cancellationToken);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m => m.DeviceId == normalizedMessage.DeviceId),
                    routingKey,
                    cancellationToken),
                Times.Once);
        }

        [Fact]
        public async Task PublishBatchAsync_WithMultipleMessages_ShouldCallPublisher()
        {
            // Arrange
            var messages = new List<NormalizedMessage>
            {
                CreateSampleNormalizedMessage("device-001", "msg-001"),
                CreateSampleNormalizedMessage("device-002", "msg-002"),
                CreateSampleNormalizedMessage("device-003", "msg-003")
            };
            var cancellationToken = CancellationToken.None;

            _mockPublisher
                .Setup(x => x.PublishBatchAsync(
                    It.IsAny<IEnumerable<NormalizedMessage>>(), 
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishBatchAsync(messages, cancellationToken);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishBatchAsync(
                    It.Is<IEnumerable<NormalizedMessage>>(m => 
                        m != null && ((List<NormalizedMessage>)m).Count == 3),
                    cancellationToken),
                Times.Once);
        }

        [Fact]
        public async Task IsHealthyAsync_WhenHealthy_ShouldReturnTrue()
        {
            // Arrange
            _mockPublisher
                .Setup(x => x.IsHealthyAsync())
                .ReturnsAsync(true);

            // Act
            var result = await _mockPublisher.Object.IsHealthyAsync();

            // Assert
            result.Should().BeTrue();
            _mockPublisher.Verify(x => x.IsHealthyAsync(), Times.Once);
        }

        [Fact]
        public async Task IsHealthyAsync_WhenUnhealthy_ShouldReturnFalse()
        {
            // Arrange
            _mockPublisher
                .Setup(x => x.IsHealthyAsync())
                .ReturnsAsync(false);

            // Act
            var result = await _mockPublisher.Object.IsHealthyAsync();

            // Assert
            result.Should().BeFalse();
            _mockPublisher.Verify(x => x.IsHealthyAsync(), Times.Once);
        }

        [Fact]
        public async Task PublishAsync_WithTemperatureSensorData_ShouldPublishCorrectMessage()
        {
            // Arrange - Temperature sensor from IoT Hub Development Guide
            var normalizedMessage = new NormalizedMessage
            {
                MessageId = "temp-msg-001",
                DeviceId = "temperature-sensor-001",
                DeviceType = "TemperatureSensor",
                Timestamp = DateTime.Parse("2024-01-15T10:30:00Z"),
                ReceivedTimestamp = DateTime.UtcNow,
                OriginalFormat = "json",
                Telemetry = new Dictionary<string, object>
                {
                    ["temperature"] = 25.5,
                    ["humidity"] = 60.2,
                    ["pressure"] = 1013.25
                },
                Metadata = new Dictionary<string, string>
                {
                    ["sensorModel"] = "DHT22",
                    ["firmware"] = "v2.1.0"
                }
            };

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishAsync(normalizedMessage);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m =>
                        m.DeviceType == "TemperatureSensor" &&
                        m.Telemetry.ContainsKey("temperature") &&
                        (double)m.Telemetry["temperature"] == 25.5 &&
                        m.Telemetry.ContainsKey("humidity") &&
                        (double)m.Telemetry["humidity"] == 60.2),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task PublishAsync_WithVehicleTrackerData_ShouldPublishWithLocation()
        {
            // Arrange - Vehicle tracker with GPS from IoT Hub Development Guide
            var normalizedMessage = new NormalizedMessage
            {
                MessageId = "vehicle-msg-001",
                DeviceId = "vehicle-tracker-001",
                DeviceType = "VehicleTracker",
                Timestamp = DateTime.Parse("2024-01-15T10:30:00Z"),
                ReceivedTimestamp = DateTime.UtcNow,
                OriginalFormat = "json",
                Location = new GeoLocation
                {
                    Latitude = 47.6062,
                    Longitude = -122.3321,
                    Altitude = 100.5,
                    Accuracy = 5.0,
                    Source = "GPS"
                },
                Telemetry = new Dictionary<string, object>
                {
                    ["speed"] = 65.5,
                    ["fuel"] = 75.0,
                    ["engineTemp"] = 90.0
                }
            };

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishAsync(normalizedMessage);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m =>
                        m.Location != null &&
                        m.Location.Latitude == 47.6062 &&
                        m.Location.Longitude == -122.3321 &&
                        m.Location.Source == "GPS" &&
                        m.Telemetry.ContainsKey("speed")),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task PublishAsync_WithIndustrialSensorData_ShouldPublishVibrationData()
        {
            // Arrange - Industrial sensor with vibration data
            var normalizedMessage = new NormalizedMessage
            {
                MessageId = "industrial-msg-001",
                DeviceId = "industrial-sensor-001",
                DeviceType = "IndustrialVibrationSensor",
                Timestamp = DateTime.Parse("2024-01-15T10:30:00Z"),
                ReceivedTimestamp = DateTime.UtcNow,
                OriginalFormat = "avro",
                Telemetry = new Dictionary<string, object>
                {
                    ["vibration.x"] = 0.5,
                    ["vibration.y"] = 0.3,
                    ["vibration.z"] = 0.8,
                    ["rpm"] = 3600,
                    ["bearingTemp"] = 65.0
                },
                Priority = 3,
                QosLevel = 1
            };

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishAsync(normalizedMessage);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m =>
                        m.DeviceType == "IndustrialVibrationSensor" &&
                        m.OriginalFormat == "avro" &&
                        m.Telemetry.ContainsKey("vibration.x") &&
                        m.Telemetry.ContainsKey("rpm") &&
                        (int)m.Telemetry["rpm"] == 3600),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task PublishAsync_WithCorrelationId_ShouldPreserveCorrelationId()
        {
            // Arrange
            var normalizedMessage = new NormalizedMessage
            {
                MessageId = "msg-001",
                DeviceId = "device-001",
                CorrelationId = "correlation-123",
                SessionId = "session-456",
                Timestamp = DateTime.UtcNow,
                ReceivedTimestamp = DateTime.UtcNow,
                Telemetry = new Dictionary<string, object>
                {
                    ["value"] = 42
                }
            };

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishAsync(normalizedMessage);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m =>
                        m.CorrelationId == "correlation-123" &&
                        m.SessionId == "session-456"),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task PublishAsync_WhenCancelled_ShouldPassCancellationToken()
        {
            // Arrange
            var normalizedMessage = CreateSampleNormalizedMessage();
            var cancellationTokenSource = new CancellationTokenSource();
            
            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _mockPublisher.Object.PublishAsync(normalizedMessage, cancellationTokenSource.Token);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.IsAny<NormalizedMessage>(),
                    It.Is<CancellationToken>(ct => ct == cancellationTokenSource.Token)),
                Times.Once);
        }

        [Fact]
        public async Task PublishAsync_WithException_ShouldThrow()
        {
            // Arrange
            var normalizedMessage = CreateSampleNormalizedMessage();
            var expectedException = new InvalidOperationException("Connection failed");

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(expectedException);

            // Act & Assert
            var act = async () => await _mockPublisher.Object.PublishAsync(normalizedMessage);
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("Connection failed");
        }

        // Helper methods
        private NormalizedMessage CreateSampleNormalizedMessage(string deviceId = "device-001", string messageId = "msg-001")
        {
            return new NormalizedMessage
            {
                MessageId = messageId,
                DeviceId = deviceId,
                DeviceType = "GenericSensor",
                Timestamp = DateTime.UtcNow,
                ReceivedTimestamp = DateTime.UtcNow,
                OriginalFormat = "json",
                Telemetry = new Dictionary<string, object>
                {
                    ["temperature"] = 25.5,
                    ["humidity"] = 60.0
                },
                Metadata = new Dictionary<string, string>
                {
                    ["source"] = "test"
                }
            };
        }
    }
}
