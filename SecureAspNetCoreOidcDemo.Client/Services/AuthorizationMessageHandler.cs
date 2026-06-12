using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace SecureAspNetCoreOidcDemo.Client.Services
{
    public class BearerTokenHandler(
        IAccessTokenProvider tokenProvider
        ) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var tokenResult = await tokenProvider.RequestAccessToken();

            if (tokenResult.TryGetToken(out var token) && token != null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue(
                    "Bearer", token.Value);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
