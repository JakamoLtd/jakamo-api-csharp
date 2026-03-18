using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml.Linq;
using Ardalis.Result;
using Jakamo.Api.DTO;
using Jakamo.Api.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jakamo.Api.Client
{
    /// <summary>
    /// A client for handling purchase order communication with Jakamo
    /// </summary>
    public class PurchaseOrderClient : BaseClient, IPurchaseOrderClient
    {
        private readonly ILogger _logger;

        /// <summary>
        /// Constructor to initialize the PurchaseOrderClient with given OAuth2 credentials
        /// </summary>
        /// <param name="client">Http Client instance</param>
        /// <param name="jakamoUrl">Url of Jakamo environment, for example https://www.thejakamo.com</param>
        /// <param name="oauth2">Client configuration options</param>
        /// <param name="loggerFactory">Optional logger factory for logging</param>
        public PurchaseOrderClient(HttpClient client, Uri jakamoUrl, Oauth2Credentials oauth2, ILoggerFactory loggerFactory = null) 
            : base(client, jakamoUrl, new Oauth2AccessTokenProvider(oauth2.ClientId, oauth2.ClientSecret, oauth2.TenantId, oauth2.ApiScope))
        {
            _logger = loggerFactory?.CreateLogger<PurchaseOrderClient>() ?? NullLogger<PurchaseOrderClient>.Instance;
            _logger.LogDebug("PurchaseOrderClient initialized with OAuth2 authentication");
        }

        /// <summary>
        /// Constructor with predefined Access token provider
        /// </summary>
        /// <param name="client">Http Client instance</param>
        /// <param name="jakamoUrl">Url of Jakamo environment, for example https://www.thejakamo.com</param>
        /// <param name="loggerFactory">Optional logger factory for logging</param>
        /// <param name="tokenProvider">Access token provider </param>
        public PurchaseOrderClient(
            HttpClient client, Uri jakamoUrl, IAccessTokenProvider tokenProvider, ILoggerFactory loggerFactory = null
            ) : base(client, jakamoUrl, tokenProvider)
        {
            _logger = loggerFactory?.CreateLogger<PurchaseOrderClient>() ?? NullLogger<PurchaseOrderClient>.Instance;
            _logger.LogDebug("PurchaseOrderClient initialized with custom access token provider");
        }
        

        /// <summary>
        /// Send a new purchase order to Jakamo
        /// </summary>
        /// <param name="orderXml">XML stream containing the order</param>
        /// <returns>Result indicating success or failure</returns>
        public async Task<Result<bool>> SendOrder(Stream orderXml)
        {
            try
            {
                _logger.LogInformation("Sending new purchase order to Jakamo");
                var response = await SendAuthenticatedRequest(HttpMethod.Post, "/api/order", orderXml);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Purchase order sent successfully. Status: {StatusCode}", response.StatusCode);
                    return Result<bool>.Success(true);
                }
                
                var responseBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to send order. Status: {StatusCode}, Reason: {Reason}, Response Body: {ResponseBody}",
                    response.StatusCode, response.ReasonPhrase, responseBody);
                return Result<bool>.Error($"HTTP {(int)response.StatusCode} ({response.ReasonPhrase}): {responseBody}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while sending purchase order");
                return Result<bool>.Error($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Update an existing purchase order
        /// </summary>
        /// <param name="orderId">The Jakamo order ID</param>
        /// <param name="orderXml">XML stream containing the updated order</param>
        /// <returns>Result indicating success or failure</returns>
        public async Task<Result<bool>> UpdateOrder(string orderId, Stream orderXml)
        {
            try
            {
                _logger.LogInformation("Updating purchase order {OrderId}", orderId);
                var response = await SendAuthenticatedRequest(HttpMethod.Put, $"/api/order/{orderId}", orderXml);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Purchase order {OrderId} updated successfully. Status: {StatusCode}", 
                        orderId, response.StatusCode);
                    return Result<bool>.Success(true);
                }
                var responseBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to update order {OrderId}. Status: {StatusCode}, Reason: {Reason}, Response Body: {ResponseBody}",
                    orderId, response.StatusCode, response.ReasonPhrase, responseBody);
                return Result<bool>.Error($"HTTP {(int)response.StatusCode} ({response.ReasonPhrase}): {responseBody}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while updating purchase order {OrderId}", orderId);
                return Result<bool>.Error($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Cancel a purchase order
        /// </summary>
        /// <param name="orderId">The Jakamo order ID</param>
        /// <param name="cancellationXml">XML stream containing the cancellation message</param>
        /// <returns>Result indicating success or failure</returns>
        public async Task<Result<bool>> CancelOrder(string orderId, Stream cancellationXml)
        {
            _logger.LogInformation("Cancelling purchase order {OrderId}", orderId);
            return await UpdateOrder(orderId, cancellationXml);
        }

        /// <summary>
        /// Mark a purchase order as received
        /// </summary>
        /// <param name="orderId">The Jakamo order ID</param>
        /// <param name="orderReceivedXml">XML stream containing the order received message</param>
        /// <returns>Result indicating success or failure</returns>
        public async Task<Result<bool>> OrderReceived(string orderId, Stream orderReceivedXml)
        {
            _logger.LogInformation("Marking purchase order {OrderId} as received", orderId);
            return await UpdateOrder(orderId, orderReceivedXml);
        }

        /// <summary>
        /// Send a status message (cancel or delivered)
        /// </summary>
        /// <param name="orderId">The Jakamo order ID</param>
        /// <param name="statusMessageXml">XML stream containing the status message</param>
        /// <returns>Result indicating success or failure</returns>
        public async Task<Result<bool>> SendStatusMessage(string orderId, Stream statusMessageXml)
        {
            try
            {
                _logger.LogInformation("Sending status message for purchase order {OrderId}", orderId);
                var response = await SendAuthenticatedRequest(
                    HttpMethod.Put, 
                    $"/api/order/{orderId}", 
                    statusMessageXml);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Status message sent successfully for order {OrderId}. Status: {StatusCode}", 
                        orderId, response.StatusCode);
                    return Result<bool>.Success(true);
                }
                
                var responseBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to send status message for order {OrderId}. Status: {StatusCode}, Reason: {Reason}, Response Body: {ResponseBody}",
                    orderId, response.StatusCode, response.ReasonPhrase, responseBody);
                return Result<bool>.Error($"HTTP {(int)response.StatusCode} ({response.ReasonPhrase}): {responseBody}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while sending status message for order {OrderId}", orderId);
                return Result<bool>.Error($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Get the next order response from the queue
        /// </summary>
        /// <returns>Result containing the order response XML stream, or NotFound if queue is empty</returns>
        public async Task<Result<PurchaseOrderDto>> GetOrderResponse()
        {
            try
            {
                _logger.LogDebug("Retrieving next order response from queue");
                var result = await SendAuthenticatedRequest(HttpMethod.Get, "/api/order/response");
                
                if (!result.IsSuccessStatusCode)
                {
                    var responseBody = await result.Content.ReadAsStringAsync();
                    _logger.LogError("Failed to retrieve order response. Status: {StatusCode}, Reason: {Reason}, Response Body: {ResponseBody}",
                        result.StatusCode, result.ReasonPhrase, responseBody);
                    return Result<PurchaseOrderDto>.Error($"HTTP {(int)result.StatusCode} ({result.ReasonPhrase}): {responseBody}");
                }

                var xmlData = await result.Content.ReadAsStreamAsync();

                if (IsQueueEmpty(xmlData)) 
                {
                    _logger.LogDebug("Order response queue is empty");
                    return Result<PurchaseOrderDto>.NotFound();
                }

                // Rewind the stream
                xmlData.Position = 0;

                var orderNumber = GetHeaderValue(result, "Jakamo-Order-Number");
                var confirmationUri = GetHeaderValue(result, "Jakamo-Confirm-Url");
                var ackUri = GetHeaderValue(result, "X-Acknowledge-Uri");

                _logger.LogInformation("Retrieved order response for order {OrderNumber}", orderNumber ?? "unknown");

                return Result<PurchaseOrderDto>.Success(new PurchaseOrderDto
                {
                    XmlStream = xmlData,
                    AcknowledgementUri = ackUri,
                    ConfirmationUri = confirmationUri,
                    OrderNumber = orderNumber
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while retrieving order response from queue");
                return Result<PurchaseOrderDto>.Error($"Exception occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Remove an order response from the queue (acknowledge receipt)
        /// </summary>
        /// <param name="acknowledgementUri">The acknowledgement URI from the order response</param>
        /// <returns>Result indicating success or failure</returns>
        public async Task<Result<bool>> RemoveOrderResponseFromQueue(string acknowledgementUri)
        {
            try
            {
                _logger.LogInformation("Acknowledging order response removal from queue");
                var response = await SendAuthenticatedRequest(HttpMethod.Post, acknowledgementUri);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Order response successfully removed from queue. Status: {StatusCode}", 
                        response.StatusCode);
                    return Result<bool>.Success(true);
                }
                
                _logger.LogError("Failed to remove order response from queue. Status: {StatusCode}, Reason: {Reason}", 
                    response.StatusCode, response.ReasonPhrase);
                return Result<bool>.Error(response.ReasonPhrase);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while removing order response from queue");
                return Result<bool>.Error($"Exception occurred: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Check if the queue is empty.
        /// Jakamo returns a status-element with the content "No more messages available." when the queue is empty
        /// </summary>
        /// <param name="xmlData">The raw XML stream from GetOrderResponse</param>
        /// <returns>true if the queue is empty, false if there are more sales orders</returns>
        private bool IsQueueEmpty(Stream xmlData)
        {
            try
            {
                _logger.LogDebug("Checking if queue is empty");
                var xml = XElement.Load(xmlData);
                
                var result = xml.ToString().Contains("No more messages available");
                if (result)
                {
                    _logger.LogDebug("Queue is empty - no more messages available");
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while parsing queue response XML");
                throw;
            }
        }
    }
}