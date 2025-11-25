using System;
using System.Threading.Tasks;
using Jakamo.Api.Interfaces;
using Microsoft.Identity.Client;

namespace Jakamo.Api.Client
{
    /// <summary>
    /// MSAL-based token provider for Oauth 2
    /// </summary>
    public class Oauth2AccessTokenProvider : IAccessTokenProvider
    {
        private readonly IConfidentialClientApplication _confidentialClientApp;
        private readonly string[] _scopes;

        /// <summary>
        /// Create a token provider using Oauth 2 client credentials flow
        /// </summary>
        /// <param name="clientId">Oauth 2 Client ID</param>
        /// <param name="clientSecret">Oauth 2 Client Secret</param>
        /// <param name="tenantId">Oauth 2 Tenant ID</param>
        /// <param name="apiScope">API scope (e.g., "https://demo.jakamoapp.com/.default")</param>
        public Oauth2AccessTokenProvider(
            string clientId,
            string clientSecret,
            string tenantId,
            string apiScope)
        {
            if (string.IsNullOrWhiteSpace(clientId))
                throw new ArgumentNullException(nameof(clientId));
            if (string.IsNullOrWhiteSpace(clientSecret))
                throw new ArgumentNullException(nameof(clientSecret));
            if (string.IsNullOrWhiteSpace(tenantId))
                throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrWhiteSpace(apiScope))
                throw new ArgumentNullException(nameof(apiScope));

            // Build the confidential client application using MSAL
            _confidentialClientApp = ConfidentialClientApplicationBuilder
                .Create(clientId)
                .WithTenantId(tenantId)
                .WithClientSecret(clientSecret)
                .Build();

            _scopes = new[] { apiScope };
        }

        /// <summary>
        /// Get an access token from Azure AD
        /// MSAL handles caching, refresh, and thread-safety automatically
        /// </summary>
        public async Task<string> GetAccessTokenAsync()
        {
            var authResult = await _confidentialClientApp
                .AcquireTokenForClient(_scopes)
                .ExecuteAsync();

            return authResult.AccessToken;
        }
    }
}