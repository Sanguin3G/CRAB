using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Crab.Api.Configuration;
using Crab.Contracts.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Crab.Api.Auth;

public sealed class DemoAuthService(IOptions<DemoAuthOptions> options, TimeProvider timeProvider)
{
    private readonly DemoAuthOptions options = options.Value;

    public DemoLoginResponse? Authenticate(string username, string password)
    {
        if (options.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("DemoAuth:SigningKey is missing or too short. Configure it through user-secrets or DemoAuth__SigningKey.");
        }

        var user = options.Users.FirstOrDefault(candidate =>
            string.Equals(candidate.Username, username?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null || !VerifyPassword(password, user.PasswordHash))
        {
            return null;
        }

        var expiresAt = timeProvider.GetUtcNow().AddMinutes(options.TokenLifetimeMinutes);
        var identity = new AuthenticatedUser(user.UserId, user.Username, user.DisplayName, user.Role);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, identity.UserId),
            new Claim(JwtRegisteredClaimNames.UniqueName, identity.Username),
            new Claim("crab_username", identity.Username),
            new Claim(ClaimTypes.Name, identity.DisplayName),
            new Claim(ClaimTypes.Role, identity.Role)
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            options.Issuer,
            options.Audience,
            claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new DemoLoginResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            identity,
            expiresAt);
    }

    public static bool VerifyPassword(string password, string encodedHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(encodedHash))
        {
            return false;
        }

        var parts = encodedHash.Split('$');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
