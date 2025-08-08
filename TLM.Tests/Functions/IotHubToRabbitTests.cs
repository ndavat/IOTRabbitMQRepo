using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Moq;
using TLM.Core.Models;
using TLM.Core.Normalization;
using TLM.Core.Services;
using TLM.Functions.Functions;
using Xunit;

namespace TLM.Tests.Functions
{
    public class IotHubToRabbitTests
    {
        private readonly Mock<IMessageNormalizer> _mockNormalizer;
        private readonly Mock<IRabbitPublisher> _mockPublisher;
        private readonly Mock<ILogger<IotHubToRabbit>> _mockLogger;
        private readonly Mock<FunctionContext> _mockContext;
        private readonly IotHubToRabbit _function;

        public IotHubToRabbitTests()
        {
            _mockNormalizer = new Mock<IMessageNormalizer>();
            _mockPublisher = new Mock<IRabbitPublisher>();
            _mockLogger = new Mock<ILogger<IotHubToRabbit>>();
            _mockContext = new Mock<FunctionContext>();
            
            _function = new IotHubToRabbit(
                _mockNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);
        }

        [Fact]
        public async Task Run_WithJsonPayload_ShouldNormalizeAndPublish()
        {
            // Arrange - JSON temperature sensor payload from IoT Hub Development Guide
            var telemetryData = new
            {
                deviceId = "sensor-001",
                timestamp = "2024-01-15T10:30:00Z",
                temperature = 25.5,
                humidity = 60.2,
                pressure = 1013.25
            };

            var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData));
            
            var expectedNormalizedMessage = new NormalizedMessage
            {
                MessageId = "msg-001",
                DeviceId = "sensor-001",
                DeviceType = "TemperatureSensor",
                Timestamp = DateTime.Parse("2024-01-15T10:30:00Z"),
                ReceivedTimestamp = DateTime.UtcNow,
                OriginalFormat = "json",
                Telemetry = new Dictionary<string, object>
                {
                    ["temperature"] = 25.5,
                    ["humidity"] = 60.2,
                    ["pressure"] = 1013.25
                }
            };

            // Setup CompositeNormalizer mock
            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });
            
            mockCompositeNormalizer
                .Setup(x => x.NormalizeAsync(It.IsAny<byte[]>()))
                .ReturnsAsync(expectedNormalizedMessage);

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act
            await functionWithComposite.Run(jsonBytes, _mockContext.Object, CancellationToken.None);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m =>
                        m.DeviceId == "sensor-001" &&
                        m.DeviceType == "TemperatureSensor" &&
                        m.Telemetry.ContainsKey("temperature")),
                    It.IsAny<CancellationToken>()),
                Times.Once);

            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("sensor-001")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task Run_WithVehicleTrackerPayload_ShouldNormalizeWithLocation()
        {
            // Arrange - Vehicle tracker with GPS location
            var telemetryData = new
            {
                deviceId = "vehicle-tracker-001",
                timestamp = "2024-01-15T10:30:00Z",
                location = new
                {
                    latitude = 47.6062,
                    longitude = -122.3321,
                    altitude = 100.5,
                    accuracy = 5.0,
                    source = "GPS"
                },
                speed = 65.5,
                fuel = 75.0
            };

            var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData));
            
            var expectedNormalizedMessage = new NormalizedMessage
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
                    ["fuel"] = 75.0
                }
            };

            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });
            
            mockCompositeNormalizer
                .Setup(x => x.NormalizeAsync(It.IsAny<byte[]>()))
                .ReturnsAsync(expectedNormalizedMessage);

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act
            await functionWithComposite.Run(jsonBytes, _mockContext.Object, CancellationToken.None);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m =>
                        m.DeviceId == "vehicle-tracker-001" &&
                        m.Location != null &&
                        m.Location.Latitude == 47.6062 &&
                        m.Location.Source == "GPS" &&
                        m.Telemetry.ContainsKey("speed")),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task Run_WithIndustrialSensorPayload_ShouldHandleComplexData()
        {
            // Arrange - Industrial sensor with nested data
            var telemetryData = new
            {
                deviceId = "industrial-sensor-001",
                timestamp = "2024-01-15T10:30:00Z",
                telemetry = new
                {
                    vibration = new
                    {
                        x = 0.5,
                        y = 0.3,
                        z = 0.8
                    },
                    temperature = new
                    {
                        bearing1 = 65.0,
                        bearing2 = 68.5,
                        motor = 75.0
                    },
                    rpm = 3600,
                    load = 85.5
                }
            };

            var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData));
            
            var expectedNormalizedMessage = new NormalizedMessage
            {
                MessageId = "industrial-msg-001",
                DeviceId = "industrial-sensor-001",
                DeviceType = "IndustrialSensor",
                Timestamp = DateTime.Parse("2024-01-15T10:30:00Z"),
                ReceivedTimestamp = DateTime.UtcNow,
                OriginalFormat = "json",
                Telemetry = new Dictionary<string, object>
                {
                    ["vibration.x"] = 0.5,
                    ["vibration.y"] = 0.3,
                    ["vibration.z"] = 0.8,
                    ["temperature.bearing1"] = 65.0,
                    ["temperature.bearing2"] = 68.5,
                    ["temperature.motor"] = 75.0,
                    ["rpm"] = 3600,
                    ["load"] = 85.5
                }
            };

            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });
            
            mockCompositeNormalizer
                .Setup(x => x.NormalizeAsync(It.IsAny<byte[]>()))
                .ReturnsAsync(expectedNormalizedMessage);

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act
            await functionWithComposite.Run(jsonBytes, _mockContext.Object, CancellationToken.None);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.Is<NormalizedMessage>(m =>
                        m.DeviceId == "industrial-sensor-001" &&
                        m.Telemetry.ContainsKey("vibration.x") &&
                        m.Telemetry.ContainsKey("temperature.motor") &&
                        m.Telemetry.ContainsKey("rpm")),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task Run_WithCorrelationAndSessionIds_ShouldPreserveMetadata()
        {
            // Arrange
            var telemetryData = new
            {
                deviceId = "device-001",
                temperature = 25.5
            };

            var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetryData));
            
            var expectedNormalizedMessage = new NormalizedMessage
            {
                MessageId = "msg-001",
                DeviceId = "device-001",
                CorrelationId = "correlation-123",
                SessionId = "session-456",
                Timestamp = DateTime.UtcNow,
                ReceivedTimestamp = DateTime.UtcNow,
                OriginalFormat = "json",
                Telemetry = new Dictionary<string, object>
                {
                    ["temperature"] = 25.5
                }
            };

            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });
            
            mockCompositeNormalizer
                .Setup(x => x.NormalizeAsync(It.IsAny<byte[]>()))
                .ReturnsAsync(expectedNormalizedMessage);

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act
            await functionWithComposite.Run(jsonBytes, _mockContext.Object, CancellationToken.None);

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
        public async Task Run_WhenNormalizerThrows_ShouldLogErrorAndRethrow()
        {
            // Arrange
            var jsonBytes = Encoding.UTF8.GetBytes("{\"invalid\": \"data\"}");
            var expectedException = new InvalidOperationException("Normalization failed");

            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });
            
            mockCompositeNormalizer
                .Setup(x => x.NormalizeAsync(It.IsAny<byte[]>()))
                .ThrowsAsync(expectedException);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act & Assert
            var act = async () => await functionWithComposite.Run(
                jsonBytes, _mockContext.Object, CancellationToken.None);
            
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("Normalization failed");

            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Failed processing")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);

            _mockPublisher.Verify(
                x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Run_WhenPublisherThrows_ShouldLogErrorAndRethrow()
        {
            // Arrange
            var jsonBytes = Encoding.UTF8.GetBytes("{\"temperature\": 25.5}");
            var normalizedMessage = new NormalizedMessage
            {
                DeviceId = "device-001",
                Telemetry = new Dictionary<string, object> { ["temperature"] = 25.5 }
            };
            var expectedException = new InvalidOperationException("RabbitMQ connection failed");

            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });
            
            mockCompositeNormalizer
                .Setup(x => x.NormalizeAsync(It.IsAny<byte[]>()))
                .ReturnsAsync(normalizedMessage);

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(expectedException);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act & Assert
            var act = async () => await functionWithComposite.Run(
                jsonBytes, _mockContext.Object, CancellationToken.None);
            
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("RabbitMQ connection failed");

            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Failed processing")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task Run_WhenNotCompositeNormalizer_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var jsonBytes = Encoding.UTF8.GetBytes("{\"temperature\": 25.5}");
            
            // Using regular IMessageNormalizer instead of CompositeNormalizer
            var function = new IotHubToRabbit(
                _mockNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act & Assert
            var act = async () => await function.Run(
                jsonBytes, _mockContext.Object, CancellationToken.None);
            
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("Expected CompositeNormalizer instance");
        }

        [Fact]
        public async Task Run_WithCancellationToken_ShouldPassToPublisher()
        {
            // Arrange
            var jsonBytes = Encoding.UTF8.GetBytes("{\"temperature\": 25.5}");
            var normalizedMessage = new NormalizedMessage
            {
                DeviceId = "device-001",
                Telemetry = new Dictionary<string, object> { ["temperature"] = 25.5 }
            };
            var cancellationTokenSource = new CancellationTokenSource();

            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });
            
            mockCompositeNormalizer
                .Setup(x => x.NormalizeAsync(It.IsAny<byte[]>()))
                .ReturnsAsync(normalizedMessage);

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act
            await functionWithComposite.Run(jsonBytes, _mockContext.Object, cancellationTokenSource.Token);

            // Assert
            _mockPublisher.Verify(
                x => x.PublishAsync(
                    It.IsAny<NormalizedMessage>(),
                    It.Is<CancellationToken>(ct => ct == cancellationTokenSource.Token)),
                Times.Once);
        }

        [Fact]
        public async Task Run_WithMultipleSensorTypes_ShouldHandleEachCorrectly()
        {
            // Arrange - Array of different sensor types
            var sensorDataSets = new[]
            {
                new { deviceId = "temp-sensor", expectedType = "TemperatureSensor" },
                new { deviceId = "pressure-sensor", expectedType = "PressureSensor" },
                new { deviceId = "humidity-sensor", expectedType = "HumiditySensor" }
            };

            var mockCompositeNormalizer = new Mock<CompositeNormalizer>(
                new List<IMessageNormalizer> { _mockNormalizer.Object });

            _mockPublisher
                .Setup(x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var functionWithComposite = new IotHubToRabbit(
                mockCompositeNormalizer.Object,
                _mockPublisher.Object,
                _mockLogger.Object);

            // Act & Assert for each sensor type
            foreach (var sensorData in sensorDataSets)
            {
                var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new 
                { 
                    deviceId = sensorData.deviceId,
                    temperature = sensorData.deviceId.Contains("temp") ? 25.5 : (double?)null,
                    pressure = sensorData.deviceId.Contains("pressure") ? 1013.25 : (double?)null,
                    humidity = sensorData.deviceId.Contains("humidity") ? 60.0 : (double?)null
                }));

                var normalizedMessage = new NormalizedMessage
                {
                    DeviceId = sensorData.deviceId,
                    DeviceType = sensorData.expectedType,
                    Telemetry = new Dictionary<string, object>()
                };

                mockCompositeNormalizer
                    .Setup(x => x.NormalizeAsync(It.Is<byte[]>(b => b.Length == jsonBytes.Length)))
                    .ReturnsAsync(normalizedMessage);

                await functionWithComposite.Run(jsonBytes, _mockContext.Object, CancellationToken.None);
            }

            // Verify all messages were published
            _mockPublisher.Verify(
                x => x.PublishAsync(It.IsAny<NormalizedMessage>(), It.IsAny<CancellationToken>()),
                Times.Exactly(3));
        }
    }
}
