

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
    public class PurchaseOrderClientTests
    {
        private IPurchaseOrderClient CreateTestClient(Mock<HttpMessageHandler> mockHttpMessageHandler)
        {
            var httpClient = new HttpClient(mockHttpMessageHandler.Object);
            
            var tokenProvider = new MockAccessTokenProvider();
            return new PurchaseOrderClient(httpClient, new Uri("https://dummy.local"), tokenProvider);
        }

        private Mock<HttpMessageHandler> CreateMockHandlerWithAuth(HttpResponseMessage mainResponse)
        {
            var mockHttpMessageHandler = new Mock<HttpMessageHandler>();
            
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
        public async Task Test_SendOrder_Returns_Success_When_OrderIsSent()
        {
            const string str = "<Order>test order</Order>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.SendOrder(stream);
            Assert.True(result.Status == ResultStatus.Ok);
            Assert.True(result.Value);
            response.Dispose();
        }

        [Fact]
        public async Task Test_SendOrder_Returns_Error_When_RequestFails()
        {
            const string str = "<Order>test order</Order>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                ReasonPhrase = "Bad Request"
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.SendOrder(stream);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("HTTP 400 (Bad Request): ", string.Join(" ", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_UpdateOrder_Returns_Success_When_OrderIsUpdated()
        {
            const string str = "<Order>updated order</Order>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.UpdateOrder("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Ok);
            Assert.True(result.Value);
            response.Dispose();
        }

        [Fact]
        public async Task Test_UpdateOrder_Returns_Error_When_RequestFails()
        {
            const string str = "<Order>updated order</Order>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.NotFound,
                ReasonPhrase = "Order not found"
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.UpdateOrder("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("HTTP 404 (Order not found): ", string.Join(" ", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_CancelOrder_Returns_Success_When_OrderIsCancelled()
        {
            const string str = "<Cancellation>cancelled</Cancellation>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.CancelOrder("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Ok);
            Assert.True(result.Value);
            response.Dispose();
        }

        [Fact]
        public async Task Test_CancelOrder_Returns_Error_When_RequestFails()
        {
            const string str = "<Cancellation>cancelled</Cancellation>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                ReasonPhrase = "Cannot cancel order"
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.CancelOrder("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("HTTP 400 (Cannot cancel order): ", string.Join(" ", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_OrderReceived_Returns_Success_When_OrderIsMarkedReceived()
        {
            const string str = "<OrderReceived>received</OrderReceived>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.OrderReceived("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Ok);
            Assert.True(result.Value);
            response.Dispose();
        }

        [Fact]
        public async Task Test_OrderReceived_Returns_Error_When_RequestFails()
        {
            const string str = "<OrderReceived>received</OrderReceived>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                ReasonPhrase = "Order already received"
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.OrderReceived("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("HTTP 400 (Order already received): ", string.Join(" ", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_SendStatusMessage_Returns_Success_When_StatusIsSent()
        {
            const string str = "<StatusMessage>delivered</StatusMessage>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.SendStatusMessage("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Ok);
            Assert.True(result.Value);
            response.Dispose();
        }

        [Fact]
        public async Task Test_SendStatusMessage_Returns_Error_When_RequestFails()
        {
            const string str = "<StatusMessage>delivered</StatusMessage>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                ReasonPhrase = "Invalid status"
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);

            var result = await client.SendStatusMessage("PO1234", stream);
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("HTTP 400 (Invalid status): ", string.Join(" ", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_GetOrderResponse_Returns_NotFoundResult_When_StatusIsNoMoreMessagesAvailable()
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

            var result = await client.GetOrderResponse();
            Assert.True(result.Status == ResultStatus.NotFound);
            response.Dispose();
        }

        [Fact]
        public async Task Test_GetOrderResponse_Returns_OrderResult_When_ResponseContainsOrder()
        {
            const string str = "<OrderResponse>confirmation</OrderResponse>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                Content = new StreamContent(stream),
                StatusCode = HttpStatusCode.OK,
                Headers =
                {
                    {"Jakamo-Order-Number", "5678"},
                    {"Jakamo-Confirm-Url", "http://dummy.local/5678"},
                    {"X-Acknowledge-Uri", "http://dummy.local/ack/5678"}
                }
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.GetOrderResponse();
            Assert.IsType<PurchaseOrderDto>(result.Value);
            var streamContents = await new StreamReader(result.Value.XmlStream).ReadToEndAsync();
            Assert.Equal("<OrderResponse>confirmation</OrderResponse>", streamContents);
            Assert.False(string.IsNullOrEmpty(result.Value.OrderNumber));
            Assert.False(string.IsNullOrEmpty(result.Value.AcknowledgementUri));
            Assert.False(string.IsNullOrEmpty(result.Value.ConfirmationUri));
            response.Dispose();
        }

        [Fact]
        public async Task Test_GetOrderResponse_Handles_CaseInsensitive_Headers()
        {
            const string str = "<OrderResponse>test</OrderResponse>";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(str));
            
            var response = new HttpResponseMessage()
            {
                Content = new StreamContent(stream),
                StatusCode = HttpStatusCode.OK,
                Headers =
                {
                    {"jakamo-order-number", "5678"},
                    {"JAKAMO-CONFIRM-URL", "http://dummy.local/5678"},
                    {"x-acknowledge-uri", "http://dummy.local/ack/5678"}
                }
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.GetOrderResponse();
            Assert.IsType<PurchaseOrderDto>(result.Value);
            Assert.Equal("5678", result.Value.OrderNumber);
            Assert.Equal("http://dummy.local/5678", result.Value.ConfirmationUri);
            Assert.Equal("http://dummy.local/ack/5678", result.Value.AcknowledgementUri);
            response.Dispose();
        }

        [Fact]
        public async Task Test_GetOrderResponse_Returns_Error_When_RequestFails()
        {
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                ReasonPhrase = "Bad Request"
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.GetOrderResponse();
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("HTTP 400 (Bad Request): ", string.Join(" ", result.Errors));
            response.Dispose();
        }

        [Fact]
        public async Task Test_RemoveOrderResponseFromQueue_Returns_Success_When_OrderRemoved()
        {
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.OK
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.RemoveOrderResponseFromQueue("https://dummy.local/ack/1234");
            Assert.True(result.Status == ResultStatus.Ok);
            Assert.True(result.Value);
            response.Dispose();
        }

        [Fact]
        public async Task Test_RemoveOrderResponseFromQueue_Returns_Error_When_OrderNotRemoved()
        {
            var response = new HttpResponseMessage()
            {
                StatusCode = HttpStatusCode.BadRequest,
                ReasonPhrase = "Bad Request"
            };
            
            var mockHttpMessageHandler = CreateMockHandlerWithAuth(response);
            var client = CreateTestClient(mockHttpMessageHandler);
            
            var result = await client.RemoveOrderResponseFromQueue("https://dummy.local/ack/1234");
            Assert.True(result.Status == ResultStatus.Error);
            Assert.Equal("Bad Request", string.Join(" ", result.Errors));
            response.Dispose();
        }
    }
}