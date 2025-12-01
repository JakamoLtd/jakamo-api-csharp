using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ardalis.Result;
using Jakamo.Api.Client;
using Jakamo.Api.DTO;
using Jakamo.Api.Interfaces;
using Moq;
using Moq.Protected;
using Xunit;


namespace Jakamo.Api.Test
{
    public class SalesOrderClientTests
    {
        private ISalesOrderClient CreateTestClient(Mock<HttpMessageHandler> mockHttpMessageHandler)
        {
            var httpClient = new HttpClient(mockHttpMessageHandler.Object);
            
            var tokenProvider = new MockAccessTokenProvider();
            return new SalesOrderClient(httpClient,new Uri("https://dummy.local"), tokenProvider);
        }

        private Mock<HttpMessageHandler> CreateMockHandlerWithAuth(HttpResponseMessage mainResponse)
        {
            var mockHttpMessageHandler = new Mock<HttpMessageHandler>();
            
            // Setup the mock to handle both token requests and API requests
            mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync((HttpRequestMessage request, CancellationToken token) =>
                {
                    // Verify that auth header was set
                    Assert.NotNull(request.Headers.Authorization);
                    Assert.Equal("Bearer", request.Headers.Authorization.Scheme);
                    Assert.Equal(MockAccessTokenProvider.TestToken, request.Headers.Authorization.Parameter);
    
                    return mainResponse;
                });
            
            return mockHttpMessageHandler;
        }

        [Fact]
        public async Task Test_GetSalesOrderAsync_Returns_NotFoundResult_When_StatusIsNoMoreMessagesAvailable()
        {
            const string str = "<status>No more messages available.</status>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                Content = new StreamContent(stream),
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.GetSalesOrderAsync();
            Assert.True(result.Status == ResultStatus.NotFound);
            response.Dispose();
        }
        
        [Fact]
        public async Task Test_GetSalesOrderAsync_Returns_OrderResult_When_ResponseContainsOrder()
        {
            const string str = "<Order>lol</Order>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                Content = new StreamContent(stream),
                StatusCode = HttpStatusCode.OK,
                Headers =
                {
                    {"Jakamo-Order-Number", "1234"},
                    {"Jakamo-Confirm-Url", "http://dummy.local/1234"},
                    {"X-Acknowledge-Uri", "http://dummy.local/1234"}
                }
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.GetSalesOrderAsync();
            Assert.IsType<SalesOrderDto>(result.Value);
            var streamContents = await new StreamReader(result.Value.XmlStream).ReadToEndAsync();
            Assert.Equal("<Order>lol</Order>", streamContents);
            Assert.False(string.IsNullOrEmpty(result.Value.OrderNumber));
            Assert.False(string.IsNullOrEmpty(result.Value.AcknowledgementUri));
            Assert.False(string.IsNullOrEmpty(result.Value.ConfirmationUri));
            response.Dispose();
        }

        [Fact]
        public async Task Test_GetSalesOrderAsync_Handles_CaseInsensitive_Headers()
        {
            const string str = "<Order>test</Order>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                Content = new StreamContent(stream),
                StatusCode = HttpStatusCode.OK,
                Headers =
                {
                    // Test with different case variations
                    {"jakamo-order-number", "1234"},
                    {"JAKAMO-CONFIRM-URL", "http://dummy.local/1234"},
                    {"x-acknowledge-uri", "http://dummy.local/1234"}
                }
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.GetSalesOrderAsync();
            Assert.IsType<SalesOrderDto>(result.Value);
            Assert.Equal("1234", result.Value.OrderNumber);
            Assert.Equal("http://dummy.local/1234", result.Value.ConfirmationUri);
            Assert.Equal("http://dummy.local/1234", result.Value.AcknowledgementUri);
            response.Dispose();
        }
        
        [Fact]
        public async Task Test_GetSalesOrders_Returns_Error_When_RequestFails()
        {
            const string str = "<Order>lol</Order>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                Content = new StreamContent(stream),
                StatusCode = HttpStatusCode.BadRequest,
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.GetSalesOrderAsync();
            Assert.IsNotType<SalesOrderDto>(result.Value);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("Bad Request", string.Join(" ", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_RemoveOrderFromQueue_Returns_Success_When_OrderRemoved()
        {
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.RemoveSalesOrderFromQueueAsync("https://dummy.local");
            Assert.IsNotType<SalesOrderDto>(result.Value);
            Assert.True(result.Status == ResultStatus.Ok);
            response.Dispose();
        }
        
        [Fact]
        public async Task Test_RemoveOrderFromQueue_Returns_Error_When_OrderNotRemoved()
        {
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.RemoveSalesOrderFromQueueAsync("https://dummy.local");
            Assert.IsNotType<SalesOrderDto>(result.Value);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("Bad Request", string.Join(" ", result.Errors));
            response.Dispose();
        }
        
        [Fact]
        public async Task Test_SendOrderResponse_Returns_Error_When_OrderNotFound()
        {
            const string str = "<errors><error>Order not found</error></errors>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                Content = new StreamContent(stream)
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.SendOrderResponseAsync(stream);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("Order not found", string.Join(" ", result.Errors));
            response.Dispose();
        }
        
        [Fact]
        public async Task Test_SendOrderResponse_Returns_Error_When_MultipleErrorsFound()
        {
            const string str = "<errors><error>Order not found</error><error>Also this is an error</error></errors>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                Content = new StreamContent(stream)
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.SendOrderResponseAsync(stream);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("Order not found;Also this is an error", string.Join(";", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_SendOrderResponse_Returns_Success_When_OrderIsConfirmed()
        {
            const string str = "<OrderConfirmation>lol</OrderConfirmation>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.SendOrderResponseAsync(stream);
            Assert.True(result.Status == ResultStatus.Ok);
            response.Dispose();
        }
        
        [Fact]
        public async Task Test_ConfirmAllOrderChanges_Returns_Success_When_OrderIsConfirmed()
        {
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.ConfirmAllChangesForSalesOrderAsync("http://dummy.local");
            Assert.True(result.Status == ResultStatus.Ok);
            response.Dispose();
        }
        
        [Fact]
        public async Task Test_ConfirmAllOrderChanges_Returns_Error_When_OrderIsNotConfirmed()
        {
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.ConfirmAllChangesForSalesOrderAsync("http://dummy.local");
            Assert.True(result.Status == ResultStatus.Error);
            response.Dispose();
        }
    }   
}