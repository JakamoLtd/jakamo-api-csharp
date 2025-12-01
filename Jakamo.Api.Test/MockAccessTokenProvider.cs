using System.Threading.Tasks;
using Jakamo.Api.Interfaces;

namespace Jakamo.Api.Test;

public class MockAccessTokenProvider : IAccessTokenProvider
{
    public const string TestToken = "TestToken";
    public Task<string> GetAccessTokenAsync()
    {
        return Task.FromResult(TestToken);
    }
}