# Jakamo API .NET Library

A .NET library that provides simplified access to the Jakamo APIs for automating business-to-business commerce workflows. This library enables seamless integration with Jakamo's platform for processing sales and purchase orders.

## Features

### Purchase Order Client
- Send new purchase orders
- Update existing purchase orders
- Send status messages to notify about order status changes such as cancellation or receiving of goods
- Retrieve order confirmations from confirmation queue
- For message specifications, see https://support.thejakamo.com/docs/technical-documentation/orders/PurchaseOrder

### Sales Order Client
- Retrieve sales orders from Jakamo
- Handle sales order acknowledgments and confirmations
- For message specifications, see https://support.thejakamo.com/docs/technical-documentation/orders/SalesOrder

## Authentication
- Oauth2 client flow authentication
- See  https://support.thejakamo.com/docs/technical-documentation/API%20authentication/oauth2

## .NET support
- Targets .NET standard 2.0
- Compatible with .NET and .NET Core 2.0+
- Compatible with .NET Framework 4.6.1-4.81


## Getting Started

For a complete working example of how to use this library, see the [`SampleApiConsumer`](SampleApiConsumer/) project included in this repository. The sample demonstrates:

- Setting up HTTP client
- Configuring OAuth2 authentication
- Fetching and processing orders
- Error handling and logging
- Queue management workflows

## Installation

Add the package reference to your project:

```
nuget add Jakamo.Api
```

## Usage Example

```c#
// Setup HttpClient
var httpClient = new HttpClient();

// Jakamo base url for either demo or production
var baseUrl = new Uri("https://demo.thejakamo.com");

// Setup authentication credentials
var oauthConfig = new Oauth2Credentials()
{
    TenantId = "environment-tenant-id",
    ClientId = "your-client-id",
    ClientSecret = "your-client-secret",
    ApiScope = "environment-api-scope"
};

var loggerFactory = new SerilogLoggerFactory();

// Create a SalesOrderClient using the client factory
var client = new SalesOrderClient(httpClient, baseUrl, oauthConfig, loggerFactory);

// Get a new sales order from queue
var result = await client.GetSalesOrderAsync();

var order = result.Value;

// Process the order...

// Remove the order from queue
await salesOrderClient.RemoveSalesOrderFromQueueAsync(order.AcknowledgementUri);
```

For detailed implementation examples, refer to the [SampleApiConsumer project](SampleApiConsumer/).

The code is Copyright (c) 2021-2025 Jakamo Osakeyhtiö and licensed under the BSD-3 license. See the LICENSE file for details. 
