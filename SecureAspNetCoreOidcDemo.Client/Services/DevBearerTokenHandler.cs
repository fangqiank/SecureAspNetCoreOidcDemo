using System.Net;
using System.Net.Http.Headers;

namespace SecureAspNetCoreOidcDemo.Client.Services;

public class DevBearerTokenHandler(DevAuthenticationStateProvider authProvider) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // 确保有 token 再发送
        if (authProvider.Token is null)
        {
            await authProvider.RefreshTokenAsync();
        }

        if (authProvider.Token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authProvider.Token);
        }

        var response = await base.SendAsync(request, cancellationToken);

        // 401 可能是旧 token（API 重启后密钥变化），刷新 token 并重试一次
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            var newToken = await authProvider.RefreshTokenAsync();
            if (newToken is not null)
            {
                using var retryRequest = await CloneAsync(request);
                retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
                response = await base.SendAsync(retryRequest, cancellationToken);
            }
        }

        return response;
    }

    private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        if (request.Content is not null)
        {
            var bytes = await request.Content.ReadAsByteArrayAsync();
            clone.Content = new ByteArrayContent(bytes);
            foreach (var h in request.Content.Headers)
                clone.Content.Headers.TryAddWithoutValidation(h.Key, h.Value);
        }

        foreach (var h in request.Headers)
            if (!string.Equals(h.Key, "Authorization", StringComparison.OrdinalIgnoreCase))
                clone.Headers.TryAddWithoutValidation(h.Key, h.Value);

        foreach (var o in request.Options)
            clone.Options.TryAdd(o.Key, o.Value);

        clone.Version = request.Version;
        return clone;
    }
}
