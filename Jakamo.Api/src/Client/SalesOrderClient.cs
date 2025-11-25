using System;
using System.IO;
using System.Linq;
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
    /// A client for handling sales order communication with Jakamo
    /// </summary>
    public class SalesOrderClient : BaseClient, ISalesOrderClient
    {
        private readonly ILogger _logger;
        
        /// <summary>
        /// Constructor to initialize the SalesOrderClient with given OAuth2 credentials
        /// </summary>
        /// <param name="client">Http Client instance</param>
        /// <param name="jakamoUrl">Url of Jakamo environment, for example https://www.thejakamo.com</param>
        /// <param name="oauth2">Client configuration options</param>
        /// <param name="loggerFactory">Optional logger factory for logging</param>
        public SalesOrderClient(HttpClient client, Uri jakamoUrl, Oauth2Credentials oauth2, ILoggerFactory loggerFactory = null) 
            : base(client, jakamoUrl, new Oauth2AccessTokenProvider(oauth2.ClientId, oauth2.ClientSecret, oauth2.TenantId, oauth2.ApiScope))
        {
            _logger = loggerFactory?.CreateLogger<SalesOrderClient>() ?? NullLogger<SalesOrderClient>.Instance;
            _logger.LogDebug("SalesOrderClient initialized with OAuth2 authentication");
        }

        /// <summary>
        /// Constructor with predefined Access token provider
        /// </summary>
        /// <param name="client">Http Client instance</param>
        /// <param name="jakamoUrl">Url of Jakamo environment, for example https://www.thejakamo.com</param>
        /// <param name="tokenProvider">Access token provider </param>
        /// <param name="loggerFactory">Optional logger factory for logging</param>
        public SalesOrderClient(
            HttpClient client, Uri jakamoUrl, IAccessTokenProvider tokenProvider, ILoggerFactory loggerFactory = null
        ) : base(client, jakamoUrl, tokenProvider)
        {
            _logger = loggerFactory?.CreateLogger<SalesOrderClient>() ?? NullLogger<SalesOrderClient>.Instance;
            _logger.LogDebug("SalesOrderClient initialized with custom access token provider");
        }

        /// <summary>
        /// Get a sales order from the Jakamo queue.
        /// </summary>
        /// <returns>A Result object containing the sales order as an XML stream and the ACK-uri</returns>
        public async Task<Result<SalesOrderDto>> GetSalesOrderAsync()
        {
            _logger.LogInformation("Retrieving Sales Order");

            var result = await TryGetSalesOrderAsync();
            
            if (!result.IsSuccessStatusCode)
            {
                return Result<SalesOrderDto>.Error(result.ReasonPhrase);
            }

            var xmlData = await result.Content.ReadAsStreamAsync();

            _logger.LogDebug("Checking if queue is empty...");
            if (IsQueueEmpty(xmlData)) 
            {
                return Result<SalesOrderDto>.NotFound();
            }

            // Rewind the stream
            xmlData.Position = 0;

            var orderNumber = GetHeaderValue(result, "Jakamo-Order-Number");
            var confirmationUri = GetHeaderValue(result, "Jakamo-Confirm-Url");
            var ackUri = GetHeaderValue(result, "X-Acknowledge-Uri");

            return Result<SalesOrderDto>.Success(new SalesOrderDto
            {
                XmlStream = xmlData,
                AcknowledgementUri = ackUri,
                ConfirmationUri = confirmationUri,
                OrderNumber = orderNumber
            });
        }

        

        private async Task<HttpResponseMessage> TryGetSalesOrderAsync()
        {
            try
            {
                return  await SendAuthenticatedRequest(HttpMethod.Get, "/api/order/response");
             
            }
            catch (HttpRequestException e)
            {
                _logger.LogError(e, "An exception was thrown while retrieving the sales order");
                throw;
            }
        }

        /// <summary>
        /// Check if the queue is empty.
        /// Jakamo returns a status-element with the content "No more messages available." when the queue is empty
        /// </summary>
        /// <param name="xmlData">The raw XML stream from GetSalesOrder</param>
        /// <returns>true if the queue is empty, false if there are more sales orders</returns>
        private bool IsQueueEmpty(Stream xmlData)
        {
            _logger.LogDebug("Loading response XML");
            var xml = XElement.Load(xmlData);
            
            var result = xml.ToString().Contains("No more messages available");
            if (result)
            {
                _logger.LogDebug("No more messages in queue");
            }

            return result;
        }
        
        /// <summary>
        /// Remove a sales order from the queue, indicating that the consumer has processed the order successfully
        /// </summary>
        /// <param name="ackUri">The acknowledgement URI to post to</param>
        /// <returns>A Success-result on success, and an Error result if there was a failure</returns>
        public async Task<Result<bool>> RemoveSalesOrderFromQueueAsync(string ackUri)
        {
            _logger.LogInformation("Attempting to remove sales order from queue");

            var result = await TryRemoveSalesOrderFromQueueAsync(ackUri);
            
            return !result.IsSuccessStatusCode 
                ? Result<bool>.Error(result.ReasonPhrase) 
                : Result<bool>.Success(true);
        }

        private async Task<HttpResponseMessage> TryRemoveSalesOrderFromQueueAsync(string ackUri)
        {
            try
            {
                return  await SendAuthenticatedRequest(HttpMethod.Post, ackUri);
            }
            catch (HttpRequestException e)
            {
                _logger.LogError(e, "An exception was thrown while removing a sales order from the queue");
                throw;
            }
        }

        /// <summary>
        /// Post an order response to Jakamo
        /// </summary>
        /// <param name="responseXml">The XML stream containing the order response</param>
        /// <returns>A Success-result on success, and an Error result if there was a failure</returns>
        public async Task<Result<bool>> SendOrderResponseAsync(Stream responseXml)
        {
            var response = await SendAuthenticatedRequest(HttpMethod.Post, "/api/orderresponse", responseXml);

            // It was successful, return the success code
            if (response.IsSuccessStatusCode) 
            {
                return Result<bool>.Success(true);
            }

            // It was not successful, try to find the error messages
            var content = await response.Content.ReadAsStreamAsync();
            var xmlDoc = XElement.Load(content);
            var errors = xmlDoc.DescendantsAndSelf("error").Select(x => x.Value).ToArray();
            return Result<bool>.Error(errors);
        }

        /// <summary>
        /// Confirm a salesorder without any changes to buyer proposed dates or quantities.
        /// </summary>
        /// <param name="confirmationUri">The URI endpoint to post to</param>
        /// <returns>A Success-result on success, and an Error result if there was a failure</returns>
        public async Task<Result<bool>> ConfirmAllChangesForSalesOrderAsync(string confirmationUri)
        {
            try
            {
                var result = await SendAuthenticatedRequest(HttpMethod.Post, confirmationUri);
              

            

                if (result == null || !result.IsSuccessStatusCode)
                {
                    return Result<bool>.Error(
                        result != null 
                            ? new [] { result.ReasonPhrase }
                            : new [] { "An unknown error occurred" }
                    );
                }
                
                return Result<bool>.Success(true);
            }
            catch (HttpRequestException e)
            {
                _logger.LogError(e, "An exception was thrown when confirming changes for sales order");
                throw;
            }
        }
    }
}