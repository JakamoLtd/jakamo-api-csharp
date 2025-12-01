namespace Jakamo.Api.Client
{
    /// <summary>
    /// Oauth2 authentication credentials
    /// </summary>
    public class Oauth2Credentials
    {
        /// <summary>
        /// OAuth2 Client Id
        /// </summary>
        public string ClientId { get; set; }
        /// <summary>
        /// OAuth2 Client Secret
        /// </summary>
        public string ClientSecret { get; set; }
        /// <summary>
        /// Oauth2 Tenant Id
        /// </summary>
        public string TenantId { get; set; }
        /// <summary>
        /// OAuth2 Api Scope
        /// </summary>
        public string ApiScope { get; set; }
    }
}