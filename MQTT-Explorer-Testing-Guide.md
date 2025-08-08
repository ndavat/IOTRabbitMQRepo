# MQTT Explorer Testing Guide for IoT Hub Application

## Overview

This guide explains how to test your IoT Hub application using MQTT Explorer, which allows you to interact with MQTT brokers and simulate device communications that your application processes.

## Application MQTT Architecture

Your IoT Hub application has two main MQTT components:

### 1. **MosquittoReceiver** (MQTT Subscriber)
- **Purpose**: Receives MQTT messages from LoRa devices via Mosquitto broker
- **Topic Pattern**: `lora/f4-20-b0-09-e4-a4-92-fc/+/up`
- **Function**: Forwards received messages to Azure IoT Hub
- **Location**: `TLM.MosquittoTrigger\MosquittoReceiver.cs`

### 2. **CosmosChevronDistributorRedirect** (MQTT Publisher)
- **Purpose**: Publishes Chevron device data from Cosmos DB to Mosquitto broker
- **Topic Pattern**: `lora/f4-20-b0-09-e4-a4-92-fc/{deviceId}/up`
- **Function**: Redirects data back to the MQTT broker for reprocessing
- **Location**: `TLM.MosquittoTrigger\CosmosChevronDistributorRedirect.cs`

## MQTT Configuration Requirements

Based on your code, you need these configuration settings in your `local.settings.json`:

```json
{
  "Values": {
    "MqttConnection": "Server=your-mosquitto-server;Port=1883;Username=your-username;Password=your-password",
    "MosquittoURL": "your-mosquitto-server-hostname",
    "MosquittoUser": "your-mqtt-username",
    "MosquittoPassword": "your-mqtt-password",
    "IotHubConnectionChevronDevices": "your-iothub-connection-string"
  }
}
```

## Installing and Setting Up MQTT Explorer

### 1. Download MQTT Explorer
- Download from: https://mqtt-explorer.com/
- Install the application on your Windows machine

### 2. Configure Connection to Your Mosquitto Broker
1. Open MQTT Explorer
2. Click "+" to add new connection
3. Enter connection details:
   - **Name**: IoT Hub Test
   - **Host**: Your Mosquitto server hostname
   - **Port**: 1883 (or 8883 for SSL)
   - **Username**: Your MQTT username
   - **Password**: Your MQTT password
   - **Protocol**: mqtt:// or mqtts:// (for SSL)

## Alternative: Using MQTT Cool Web Client

### Steps to Connect to MQTT Cool Test Client

As an alternative to installing MQTT Explorer, you can use the web-based MQTT Cool client for testing:

#### 1. Access the Web Client
- Open your web browser
- Navigate to: https://testclient-cloud.mqtt.cool/
- No installation required - runs directly in browser

#### 2. Configure Connection Settings
1. **Click "Settings" or "Connection" tab**
2. **Enter your Mosquitto broker details**:
   - **Host**: Your Mosquitto server hostname (e.g., `your-mosquitto-server.com`)
   - **Port**: `1883` (for non-SSL) or `8883` (for SSL/TLS)
   - **Client ID**: Leave auto-generated or enter custom ID (e.g., `IoTHubTester_001`)
   - **Username**: Your MQTT username
   - **Password**: Your MQTT password
   - **Keep Alive**: `60` seconds (default)
   - **Clean Session**: Check this box (recommended for testing)

#### 3. SSL/TLS Configuration (if needed)
- **For SSL connections (port 8883)**:
  - Check "Use SSL/TLS"
  - Select protocol version (usually TLS 1.2 or higher)
  - Upload certificates if using client certificates

#### 4. Connect to Broker
1. Click **"Connect"** button
2. Status should change to **"Connected"**
3. Green indicator should appear showing active connection

#### 5. Subscribe to Topics
1. **Navigate to "Subscribe" section**
2. **Enter topic pattern**: `lora/f4-20-b0-09-e4-a4-92-fc/+/up`
3. **Set QoS level**: `1` or `2`
4. **Click "Subscribe"**
5. **Verify subscription** appears in active subscriptions list

#### 6. Publish Test Messages
1. **Go to "Publish" section**
2. **Configure message**:
   - **Topic**: `lora/f4-20-b0-09-e4-a4-92-fc/TEST_DEVICE_001/up`
   - **QoS**: `1`
   - **Retain**: `false`
   - **Payload**: Use sample JSON from test scenarios below

#### 7. Monitor Messages
- **Received messages** appear in the "Messages" or "Log" section
- **Real-time updates** show incoming messages
- **Message details** include timestamp, topic, QoS, and payload

#### Advantages of MQTT Cool Web Client:
- ✅ **No installation required** - runs in any modern browser
- ✅ **Cross-platform** - works on Windows, Mac, Linux
- ✅ **Quick testing** - immediate access without setup
- ✅ **SSL/TLS support** - secure connections available
- ✅ **Message history** - view recent messages
- ✅ **Multiple subscriptions** - monitor various topics simultaneously

#### Limitations:
- ⚠️ **Internet required** - web-based tool needs connectivity
- ⚠️ **Browser dependent** - performance varies by browser
- ⚠️ **Limited offline features** - cannot save configurations locally

## Testing Scenarios

### Scenario 1: Testing MosquittoReceiver (Simulate Device Messages)

#### Purpose
Test if your Azure Function can receive and process MQTT messages from simulated LoRa devices.

#### Steps
1. **Connect to Mosquitto Broker** using MQTT Explorer
2. **Navigate to Publish Tab**
3. **Configure Message**:
   - **Topic**: `lora/f4-20-b0-09-e4-a4-92-fc/TEST_DEVICE_001/up`
   - **Payload**: Sample LoRa device message (JSON format)
   - **QoS**: 1 or 2
   - **Retain**: false

#### Sample Test Payloads

**Basic Chevron TLM Message**:
```json
{
  "deveui": "TEST_DEVICE_001",
  "timestamp": "2025-07-29T10:30:00Z",
  "data": "0102030405060708",
  "rssi": -85,
  "snr": 7.5,
  "gatewayId": "f4-20-b0-09-e4-a4-92-fc",
  "frequency": 868100000,
  "dataRate": "SF7BW125"
}
```

**Complex Device Event Message**:
```json
{
  "deveui": "TEST_DEVICE_002",
  "timestamp": "2025-07-29T10:35:00Z",
  "data": "0A1B2C3D4E5F6789",
  "rssi": -92,
  "snr": 5.2,
  "gatewayId": "f4-20-b0-09-e4-a4-92-fc",
  "frequency": 868300000,
  "dataRate": "SF8BW125",
  "battery": 3.6,
  "temperature": 22.5
}
```

#### Expected Results
- Your `MosquittoReceiver` function should trigger
- Message should be forwarded to Azure IoT Hub
- Check Azure Function logs for processing confirmation

### Scenario 2: Testing CosmosChevronDistributorRedirect (Monitor Outbound Messages)

#### Purpose
Monitor messages that your application publishes back to the MQTT broker from Cosmos DB.

#### Steps
1. **Subscribe to Topics** in MQTT Explorer:
   - **Topic**: `lora/f4-20-b0-09-e4-a4-92-fc/+/up`
   - This wildcard subscription will capture all device messages

2. **Add Test Data to Cosmos DB** (simulate the trigger)
   - Insert sample data into your `ChevronTLM` collection
   - The `CosmosChevronDistributorRedirect` function should trigger

3. **Monitor Messages** in MQTT Explorer
   - Check if messages appear under the subscribed topics
   - Verify message content and formatting

#### Expected Results
- Messages should appear in MQTT Explorer under device-specific topics
- Topic format: `lora/f4-20-b0-09-e4-a4-92-fc/{deviceId}/up`
- Message payload should contain Cosmos DB document data

### Scenario 3: End-to-End Testing

#### Purpose
Test the complete message flow through your system.

#### Steps
1. **Publish Test Message** via MQTT Explorer
   ```
   Topic: lora/f4-20-b0-09-e4-a4-92-fc/E2E_TEST_001/up
   Payload: Your test JSON
   ```

2. **Monitor Processing Chain**:
   - MosquittoReceiver processes the message
   - Message flows through Azure IoT Hub
   - Distributor processes and normalizes data
   - Data gets stored in SQL/Cosmos DB
   - CosmosChevronDistributorRedirect may republish

3. **Verify Results**:
   - Check database for stored normalized messages
   - Monitor MQTT topics for any republished messages
   - Review Azure Function logs for processing status

## MQTT Explorer Features for Testing

### 1. Message History
- View all received messages
- Filter by topic or content
- Export message logs for analysis

### 2. Topic Tree View
- Visual representation of topic hierarchy
- Easy navigation to specific device topics
- Real-time message counter per topic

### 3. Message Inspector
- View raw message payload
- Examine message properties
- Copy/paste message content

### 4. Publish Templates
- Save frequently used test messages
- Create message templates for different device types
- Quick publishing with variable substitution

## Troubleshooting

### Connection Issues
- **Cannot connect to Mosquitto**: Check hostname, port, and credentials
- **SSL/TLS errors**: Verify certificate configuration
- **Authentication failed**: Validate username/password

### Message Flow Issues
- **Messages not received**: Check topic patterns and wildcards
- **Function not triggering**: Verify connection string configuration
- **Data not processed**: Check Azure Function logs for errors

### Common Test Scenarios

#### Device Registration Testing
```
Topic: lora/f4-20-b0-09-e4-a4-92-fc/NEW_DEVICE_123/up
Payload: Registration message with device metadata
```

#### Battery Alert Testing
```
Topic: lora/f4-20-b0-09-e4-a4-92-fc/LOW_BATTERY_DEVICE/up
Payload: Message with battery level below threshold
```

#### Sensor Data Testing
```
Topic: lora/f4-20-b0-09-e4-a4-92-fc/SENSOR_DEVICE_456/up
Payload: Message with various sensor readings
```

## Advanced Testing

### Load Testing
1. Use MQTT Explorer's scripting features
2. Publish multiple messages rapidly
3. Monitor system performance and message processing

### Message Validation
1. Test with malformed JSON
2. Test with missing required fields
3. Test with invalid data types
4. Verify error handling and logging

### Security Testing
1. Test with wrong credentials
2. Test unauthorized topic access
3. Verify SSL/TLS encryption

## Monitoring and Logging

### Azure Function Logs
- Monitor real-time logs during testing
- Check for error messages and warnings
- Verify message processing timestamps

### Database Verification
- Check SQL Database for normalized messages
- Verify Cosmos DB for document storage
- Monitor data transformation accuracy

### MQTT Broker Logs
- Review Mosquitto broker logs
- Check connection and subscription logs
- Monitor message delivery confirmations

## Best Practices

1. **Start Simple**: Begin with basic connectivity tests
2. **Use Realistic Data**: Test with actual device message formats
3. **Monitor Resources**: Watch Azure Function execution metrics
4. **Document Results**: Keep records of test scenarios and outcomes
5. **Automate Where Possible**: Create reusable test message templates

## Sample Test Checklist

- [ ] MQTT Explorer connects to Mosquitto broker
- [ ] Can publish messages to device topics
- [ ] MosquittoReceiver function triggers on message receipt
- [ ] Messages are forwarded to Azure IoT Hub
- [ ] Data flows through the processing pipeline
- [ ] Normalized messages are stored in database
- [ ] Error handling works correctly
- [ ] Message republishing functions as expected
- [ ] End-to-end data integrity is maintained

## Quick Reference: MQTT Client Comparison

### MQTT Explorer (Desktop Application)
- **URL**: https://mqtt-explorer.com/
- **Best For**: Detailed analysis, offline work, advanced features
- **Pros**: Full-featured, persistent settings, topic tree visualization
- **Cons**: Requires installation, Windows/Mac/Linux specific

### MQTT Cool Web Client
- **URL**: https://testclient-cloud.mqtt.cool/
- **Best For**: Quick testing, cross-platform, no installation
- **Pros**: Browser-based, instant access, universal compatibility
- **Cons**: Internet required, limited advanced features

### Connection Quick Setup for Your IoT Hub:
```
Host: your-mosquitto-server-hostname
Port: 1883 (non-SSL) or 8883 (SSL)
Topics to Subscribe: lora/f4-20-b0-09-e4-a4-92-fc/+/up
Topics to Publish: lora/f4-20-b0-09-e4-a4-92-fc/{deviceId}/up
```

This guide provides a comprehensive approach to testing your IoT Hub application with MQTT Explorer, covering all major components and scenarios.
