using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.JSInterop;
using SecureAspNetCoreOidcDemo.Client;
using SecureAspNetCoreOidcDemo.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var useDevAuth = builder.Configuration.GetValue<bool>("UseDevAuth");
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7000";

if (useDevAuth)
{
    // 开发模式：从 API 的 dev token 端点获取真实 JWT
    var tokenClient = new HttpClient { BaseAddress = new Uri(apiBaseUrl) };

    builder.Services.AddScoped<DevAuthenticationStateProvider>(sp =>
        new DevAuthenticationStateProvider(tokenClient, sp.GetRequiredService<IJSRuntime>()));
    builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<DevAuthenticationStateProvider>());
    builder.Services.AddAuthorizationCore();

    // 使用 DevBearerTokenHandler 附加 JWT
    builder.Services.AddScoped<DevBearerTokenHandler>();

    builder.Services.AddHttpClient("SecureApi", client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    })
    .AddHttpMessageHandler<DevBearerTokenHandler>();
}
else
{
    // 生产模式：使用 Entra ID OIDC 认证
    builder.Services.AddOidcAuthentication(options =>
    {
        builder.Configuration.Bind("EntraId", options.ProviderOptions);
        options.ProviderOptions.ResponseType = "code";
        options.ProviderOptions.DefaultScopes.Add("api://YOUR_API_CLIENT_ID/games:all");

        options.UserOptions.NameClaim = "name";
        options.UserOptions.RoleClaim = "roles";
    });

    builder.Services.AddScoped<BearerTokenHandler>();

    builder.Services.AddHttpClient("SecureApi", client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    })
    .AddHttpMessageHandler<BearerTokenHandler>();
}

builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>()
    .CreateClient("SecureApi"));

builder.Services.AddScoped<GameService>();

var host = builder.Build();

// 开发模式：启动时从 cookie 恢复 token
if (useDevAuth)
{
    var devProvider = host.Services.GetRequiredService<DevAuthenticationStateProvider>();
    await devProvider.RestoreFromCookieAsync();
}

await host.RunAsync();
