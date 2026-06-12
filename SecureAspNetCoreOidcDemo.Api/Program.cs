using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using SecureAspNetCoreOidcDemo.Api.Services;
var builder = WebApplication.CreateBuilder(args);
var useDevAuth = builder.Configuration.GetValue<bool>("UseDevAuth");
if (useDevAuth)
{
    // 开发模式：使用本地 RSA 密钥签发和验证 JWT
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                IssuerSigningKey = DevTokenService.SecurityKey,
                ValidIssuer = "DevAuth",
                ValidAudience = "DevApi",
                NameClaimType = "name",
                RoleClaimType = "roles"
            };
            // 阻止 JWT handler 将 "scp" 映射为 "http://schemas.microsoft.com/identity/claims/scope"
            options.MapInboundClaims = false;
        });
}
else
{
    // 生产模式：使用 Entra ID 验证 JWT
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = $"https://login.microsoftonline.com/{builder.Configuration["EntraId:TenantId"]}/v2.0";
            options.Audience = builder.Configuration["EntraId:ClientId"];
            options.TokenValidationParameters = new TokenValidationParameters
            {
                NameClaimType = "name",
                RoleClaimType = "roles"
            };
            options.MapInboundClaims = false;
        });
}
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("read_access", policy =>
    {
        policy.RequireAssertion(context =>
            context.User.HasClaim("scp", "games:all") ||
            context.User.HasClaim("scp", "Games.Read"));
    });
    options.AddPolicy("write_access", policy =>
    {
        policy.RequireAssertion(context =>
            context.User.HasClaim("scp", "games:all") ||
            context.User.HasClaim("scp", "Games.Write"));
    });
});
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var corsOrigins = builder.Configuration.GetValue<string>("Cors:AllowedOrigins");
        var origins = !string.IsNullOrEmpty(corsOrigins)
            ? corsOrigins.Split(",", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            : new[] { "https://localhost:5001", "http://localhost:5000" };
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
builder.Services.AddOpenApi();
if (useDevAuth)
{
    builder.Services.AddSingleton<DevTokenService>();
}
var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
// 开发模式：暴露 token 签发端点（无需认证）
if (useDevAuth)
{
    app.MapGet("/api/dev/token", ([FromServices] DevTokenService tokenService) => tokenService.GenerateToken())
        .AllowAnonymous();
}
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

