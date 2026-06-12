using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace SecureAspNetCoreOidcDemo.Client.Services;

public class DevAuthenticationStateProvider : AuthenticationStateProvider
{
    private const string CookieName = "dev_access_token";
    private readonly HttpClient _tokenClient;
    private readonly IJSRuntime _js;
    private string? _token;
    private bool _isAuthenticated;

    public string? Token => _token;

    public DevAuthenticationStateProvider(HttpClient tokenClient, IJSRuntime js)
    {
        _tokenClient = tokenClient;
        _js = js;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!_isAuthenticated)
        {
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
        }

        var claims = new[]
        {
            new Claim("name", "Dev User"),
            new Claim("scp", "games:all"),
            new Claim("roles", "Admin"),
        };

        var identity = new ClaimsIdentity(claims, "DevJwt");
        var principal = new ClaimsPrincipal(identity);

        return Task.FromResult(new AuthenticationState(principal));
    }

    /// <summary>
    /// 应用启动时从 cookie 恢复 token，校验 JWT 未过期
    /// </summary>
    public async Task RestoreFromCookieAsync()
    {
        var token = await GetCookieAsync(CookieName);
        if (!string.IsNullOrEmpty(token) && !IsTokenExpired(token))
        {
            _token = token;
            _isAuthenticated = true;
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
        else
        {
            // token 过期或不存在，清除 cookie
            await DeleteCookieAsync(CookieName);
        }
    }

    /// <summary>
    /// 登录：获取 token 并写入 cookie
    /// </summary>
    public async Task LoginAsync()
    {
        try
        {
            _token = await _tokenClient.GetStringAsync("/api/dev/token");
            _isAuthenticated = true;

            // 写入 cookie，1 小时过期（与 token 一致）
            await SetCookieAsync(CookieName, _token, 60);

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
        catch (HttpRequestException)
        {
            // 网络异常或 API 不可用，保持未认证状态
            _token = null;
            _isAuthenticated = false;
        }
    }

    /// <summary>
    /// 静默刷新 token（不触发认证状态变更通知）
    /// </summary>
    public async Task<string?> RefreshTokenAsync()
    {
        try
        {
            _token = await _tokenClient.GetStringAsync("/api/dev/token");
            _isAuthenticated = true;
            await SetCookieAsync(CookieName, _token, 60);
            return _token;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    /// <summary>
    /// 登出：清除 token 和 cookie
    /// </summary>
    public async Task LogoutAsync()
    {
        _token = null;
        _isAuthenticated = false;

        await DeleteCookieAsync(CookieName);

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private static bool IsTokenExpired(string token)
    {
        try
        {
            // JWT 结构: header.payload.signature，解析 payload 中的 exp 字段
            var parts = token.Split('.');
            if (parts.Length != 3) return true;

            var payload = parts[1];
            // Base64Url 补齐 padding
            payload = payload.Replace('-', '+').Replace('_', '_');
            var padding = payload.Length % 4;
            if (padding != 0) payload += new string('=', 4 - padding);

            var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            var expMatch = System.Text.RegularExpressions.Regex.Match(json, @"""exp""\s*:\s*(\d+)");
            if (!expMatch.Success) return true;

            var exp = DateTimeOffset.FromUnixTimeSeconds(long.Parse(expMatch.Groups[1].Value));
            return exp < DateTimeOffset.UtcNow;
        }
        catch
        {
            return true; // 解析失败视为过期
        }
    }

    private async Task<string?> GetCookieAsync(string name)
    {
        var cookie = await _js.InvokeAsync<string>("eval", "document.cookie");
        var pair = cookie.Split(';')
            .Select(c => c.Trim())
            .FirstOrDefault(c => c.StartsWith($"{name}="));
        if (pair is null) return null;

        var encodedValue = pair[$"{name}=".Length..];
        return Uri.UnescapeDataString(encodedValue);
    }

    private async Task SetCookieAsync(string name, string value, int expiresMinutes)
    {
        var encoded = Uri.EscapeDataString(value);
        await _js.InvokeVoidAsync("eval",
            $"document.cookie = \"{name}={encoded}; path=/; max-age={expiresMinutes * 60}; SameSite=Strict\"");
    }

    private async Task DeleteCookieAsync(string name)
    {
        await _js.InvokeVoidAsync("eval",
            $"document.cookie = \"{name}=; path=/; max-age=0\"");
    }
}
