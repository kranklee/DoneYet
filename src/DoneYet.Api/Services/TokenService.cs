using System.Text;
using DoneYet.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DoneYet.Api.Services;

public class JwtOptions
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = "DoneYet.Api";
    public string Audience { get; set; } = "DoneYet.Client";

    public string Key { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 480;

    public SymmetricSecurityKey SigningKey()
    {
        if (string.IsNullOrWhiteSpace(Key) || Encoding.UTF8.GetByteCount(Key) < 32)
            throw new InvalidOperationException("Jwt:Key must be set and at least 32 characters long.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
    }
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}

public sealed class TokenService(IOptions<JwtOptions> options) : ITokenService
{
    // Short claim names. The JWT handler is configured with MapInboundClaims = false so they arrive unchanged.
    public const string ClaimSubject = "sub";
    public const string ClaimName = "name";
    public const string ClaimEmail = "email";
    public const string ClaimRole = "role";

    private readonly JwtOptions _options = options.Value;
    private readonly JsonWebTokenHandler _handler = new();

    public (string Token, DateTime ExpiresAt) CreateToken(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(_options.SigningKey(), SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                [ClaimSubject] = user.Id.ToString(),
                [ClaimName] = user.FullName,
                [ClaimEmail] = user.Email,
                [ClaimRole] = user.Role.ToString()
            }
        };

        return (_handler.CreateToken(descriptor), expiresAt);
    }
}
