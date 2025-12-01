using System.Xml.Linq;
using Ardalis.Result;
using Jakamo.Api.Client;
using Serilog;
using Serilog.Extensions.Logging;




// OAuth Configuration - Replace these with your actual values
// https://support.thejakamo.com/docs/technical-documentation/API%20authentication/oauth2
var oauthConfig = new Oauth2Credentials()
{
    TenantId = "environment-tenant-id",
    ClientId = "your-client-id",
    ClientSecret = "your-client-secret",
    ApiScope = "environment-api-scope"
};

// Jakamo base url for either demo or production
var baseUrl = new Uri("https://demo.thejakamo.com");


// Setup HttpClient
var httpClient = new HttpClient();


// Setup logging
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();


var loggerFactory = new SerilogLoggerFactory();



// Create a SalesOrderClient using the client factory
var client = new SalesOrderClient(httpClient, baseUrl, oauthConfig, loggerFactory);

Console.WriteLine("Starting to fetch sales orders...");
Console.WriteLine("==============================");

// Fetch and process sales orders
while (true)
{
    var result = await client.GetSalesOrderAsync();

    // If we have no more results, break out of the loop
    if (result.Status == ResultStatus.NotFound)
    {
        Console.WriteLine("No more messages in queue.");
        break;
    }
    
    if (result.Status != ResultStatus.Ok)
    {
        Console.WriteLine("There was an error: " + string.Join(", ", result.Errors));
        break;
    }

    var so = result.Value;
    Console.WriteLine($"\nOrder number: {so.OrderNumber}");
    Console.WriteLine($"Confirmation URI: {so.ConfirmationUri}");
    Console.WriteLine($"Acknowledgement URI: {so.AcknowledgementUri}");
    
    if (so.XmlStream != null)
    {
        // Write the indented and formatted XML to a file
        // Normally you'd write so.XmlStream directly to a FileStream
        // or however you wish to process it. The formatting is only for
        // example purposes
        Console.WriteLine($"Writing {so.OrderNumber}.xml");
        var doc = XDocument.Load(so.XmlStream);
        await File.WriteAllTextAsync($"{so.OrderNumber}.xml", doc.ToString());
    }

    // Confirm all changes to the order
    Console.WriteLine("Confirming all changes to order...");
    var confirmAllResult = await client.ConfirmAllChangesForSalesOrderAsync(so.ConfirmationUri);
    
    Console.WriteLine(confirmAllResult.Value
        ? $"✓ Successfully confirmed order at {so.ConfirmationUri}"
        : $"✗ Error confirming order: {string.Join("; ", confirmAllResult.Errors)}");
    
    // Remove from queue
    var removeResult = await client.RemoveSalesOrderFromQueueAsync(so.AcknowledgementUri);
    Console.WriteLine(removeResult.Value
        ? $"✓ Successfully removed {so.OrderNumber} from queue"
        : $"✗ Error removing the order: {string.Join(" ", removeResult.Errors)}");    

    Console.WriteLine("------------------------------");
}

// Example: Send an order response
Console.WriteLine("\nSending order response...");
var responseFilePath = "OrderResponse_example.xml";

if (File.Exists(responseFilePath))
{
    using var fileStream = File.OpenRead(responseFilePath);
    var orderResponseResult = await client.SendOrderResponseAsync(fileStream);
    
    Console.WriteLine(orderResponseResult.Value
        ? "✓ Successfully posted OrderResponse"
        : $"✗ Error sending OrderResponse. Server responded with {string.Join(" ", orderResponseResult.Errors)}");
}
else
{
    Console.WriteLine($"✗ Order response file not found: {responseFilePath}");
}

Console.WriteLine("\nDone!");
Log.CloseAndFlush();