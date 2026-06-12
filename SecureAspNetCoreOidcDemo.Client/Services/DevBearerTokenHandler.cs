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

        // 在首次发送前 buffer content，确保重试时能 clone
        if (request.Content is not null)
        {
            await request.Content.LoadIntoBufferAsync(cancellationToken);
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
                using var retryRequest = CloneRequest(request);
                retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
                response.Dispose();
                response = await base.SendAsync(retryRequest, cancellationToken);
            }
        }

        return response;
    }

    private static HttpRequestMessage CloneRequest(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        if (request.Content is not null)
        {
            clone.Content = new ByteArrayContent(
                request.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult());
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

