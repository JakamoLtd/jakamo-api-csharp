using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Jakamo.Api.Interfaces;
using Microsoft.Extensions.Logging;

namespace Jakamo.Api.Client
{
    /// <summary>
    /// Base client for Jakamo API communication
    /// </summary>
    public abstract class BaseClient
    {
        private readonly HttpClient _httpClient;
        private readonly IAccessTokenProvider _tokenProvider;

        /// <summary>
        /// Instantiate a new Jakamo API Client with a token provider
        /// </summary>
        /// <param name="client">HttpClient instance</param>
        /// <param name="baseUrl">Base Url of requests</param>
        /// <param name="tokenProvider">Optional override for access token provider. </param>
        protected BaseClient(HttpClient client, Uri baseUrl, IAccessTokenProvider tokenProvider)
        {
            _httpClient = client ?? throw new ArgumentNullException(nameof(client));
            _httpClient.BaseAddress = baseUrl;
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/xml");
            _tokenProvider = tokenProvider;
        }

        /// <summary>
        /// Gets a valid access token via the token provider
        /// </summary>
        private async Task<string> GetAccessToken()
        {
            return await _tokenProvider.GetAccessTokenAsync();
        }

        /// <summary>
        /// Creates an authenticated HTTP request with Bearer token
        /// </summary>
        private async Task<HttpRequestMessage> CreateAuthenticatedRequest(HttpMethod method, string uri)
        {
            var accessToken = await GetAccessToken();

            var request = new HttpRequestMessage(method, uri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            return request;
        }

        /// <summary>
        /// Helper method to send an authenticated request with optional XML content
        /// </summary>
        protected async Task<HttpResponseMessage> SendAuthenticatedRequest(
            HttpMethod method,
            string uri,
            System.IO.Stream xmlContent = null)
        {
            var request = await CreateAuthenticatedRequest(method, uri);

            if (xmlContent != null)
            {
                request.Content = new StreamContent(xmlContent);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/xml");
            }

            return await _httpClient.SendAsync(request);
        }
        
        /// <summary>
        /// Get a header value from the HTTP response (case-insensitive)
        /// </summary>
        protected string GetHeaderValue(HttpResponseMessage response, string headerName)
        {
            return response.Headers
                .FirstOrDefault(h => string.Equals(h.Key, headerName, StringComparison.OrdinalIgnoreCase))
                .Value
                ?.FirstOrDefault();
        }
    }
}