using System.Threading.Tasks;

namespace Jakamo.Api.Interfaces
{
    /// <summary>
    /// Interface for providing access tokens
    /// </summary>
    public interface IAccessTokenProvider
    {
        /// <summary>
        /// Gets a valid access token
        /// </summary>
        Task<string> GetAccessTokenAsync();
    }
}