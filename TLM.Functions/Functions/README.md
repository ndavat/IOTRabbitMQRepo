# IoT Hub to RabbitMQ Function

## Overview
The `IotHubToRabbit` function is an Azure Function that processes messages from Azure IoT Hub via Event Hub trigger and forwards them to RabbitMQ after normalization.

## Features
- **Event Hub Trigger**: Processes messages from IoT Hub's built-in Event Hub endpoint
- **Multi-format Support**: Automatically detects and normalizes both JSON and Avro message formats
- **Avro-first Processing**: Attempts Avro deserialization first for better structure, falls back to JSON
- **RabbitMQ Publishing**: Forwards normalized messages to RabbitMQ for downstream processing
- **Error Handling**: Includes proper error logging and allows Azure Functions retry policy to handle failures

## Configuration

### Local Development (local.settings.json)
```json
{
    "IsEncrypted": false,
    "Values": {
        "AzureWebJobsStorage": "UseDevelopmentStorage=true",
        "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
        "IotHubEventHubName": "your-iothub-eventhub-name",
        "IotHubConnection": "your-iothub-eventhub-connection-string"
    }
}
```

### Application Settings (appsettings.json)
```json
{
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest",
    "VirtualHost": "/",
    "ExchangeName": "tlm-exchange",
    "QueueName": "tlm-queue",
    "RoutingKey": "tlm.messages"
  }
}
```

## IoT Hub Configuration

1. **Get the Event Hub-compatible endpoint**:
   - Navigate to your IoT Hub in Azure Portal
   - Go to "Built-in endpoints" → "Events"
   - Copy the "Event Hub-compatible endpoint" connection string
   - Use this as the `IotHubConnection` value

2. **Get the Event Hub name**:
   - In the same "Built-in endpoints" section
   - Copy the "Event Hub-compatible name"
   - Use this as the `IotHubEventHubName` value

## Message Processing Flow

1. **Message Reception**: Function receives raw bytes from IoT Hub Event Hub trigger
2. **Format Detection**: CompositeNormalizer detects message format (Avro or JSON)
3. **Normalization**: 
   - Tries Avro normalization first (structured binary format)
   - Falls back to JSON if Avro fails
   - Creates a `NormalizedMessage` with standard fields
4. **Publishing**: Sends normalized message to RabbitMQ
5. **Error Handling**: Logs errors and allows Azure Functions retry policy to handle retries

## Supported Message Formats

### JSON Format
```json
{
    "deviceId": "device001",
    "temperature": 25.5,
    "humidity": 60,
    "timestamp": "2024-01-08T10:30:00Z"
}
```

### Avro Format
Binary format with schema-based serialization for efficient processing.

## Monitoring

- **Application Insights**: Integrated for telemetry and monitoring
- **Logging**: Structured logging with device ID for traceability
- **Error Tracking**: Failed messages are logged with full exception details

## Deployment Considerations

1. **Batch Processing**: Currently configured for single message processing (`IsBatched = false`)
   - For high throughput, consider enabling batch processing
   
2. **Connection Pooling**: RabbitMQ publisher uses connection pooling by default for better performance

3. **Retry Policy**: Configure Azure Functions retry policy in host.json:
```json
{
  "extensions": {
    "eventHubs": {
      "maxEventBatchSize": 100,
      "batchCheckpointFrequency": 1,
      "prefetchCount": 300
    }
  }
}
```

## Testing

1. **Send test message to IoT Hub**:
```bash
# Using Azure CLI
az iot device send-d2c-message --hub-name <hub-name> --device-id <device-id> --data '{"temperature":25.5}'
```

2. **Monitor function logs**:
   - Check Application Insights for telemetry
   - View function logs in Azure Portal or locally

3. **Verify RabbitMQ**:
   - Check RabbitMQ management UI
   - Verify messages in configured queue

## Troubleshooting

- **Connection Issues**: Verify IoT Hub and RabbitMQ connection strings
- **Format Errors**: Check message format matches expected JSON or Avro schema
- **Missing Messages**: Verify Event Hub consumer group settings
- **Performance**: Consider enabling batch processing for high message volumes
