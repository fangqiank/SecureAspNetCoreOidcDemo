using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace SecureAspNetCoreOidcDemo.Api.Services;

public class DevTokenService
{
    private static readonly RSA _rsa = RSA.Create(2048);
    private static readonly RsaSecurityKey _securityKey = new(_rsa)
    {
        KeyId = "dev-key-001"
    };

    public static SecurityKey SecurityKey => _securityKey;

    public string GenerateToken()
    {
        var claims = new[]
        {
            new Claim("name", "Dev User"),
            new Claim("scp", "games:all"),
            new Claim("roles", "Admin"),
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Issuer = "DevAuth",
            Audience = "DevApi",
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(_securityKey, SecurityAlgorithms.RsaSha256)
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.CreateEncodedJwt(tokenDescriptor);
    }
}
