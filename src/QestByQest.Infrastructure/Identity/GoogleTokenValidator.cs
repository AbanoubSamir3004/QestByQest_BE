using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QestByQest.Application.Abstractions;
using QestByQest.Infrastructure.Options;

namespace QestByQest.Infrastructure.Identity;

public class GoogleTokenValidator(IOptions<GoogleOptions> options, ILogger<GoogleTokenValidator> logger)
    : IGoogleTokenValidator
{
    public async Task<GoogleUser?> ValidateAsync(string idToken, CancellationToken ct)
    {
        var clientIds = options.Value.ClientIds.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
        // Without an audience list any Google app's token would be accepted, so refuse instead.
        if (clientIds.Length == 0)
        {
            logger.LogError("Google sign-in is disabled: Google:ClientIds is empty.");
            return null;
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken, new GoogleJsonWebSignature.ValidationSettings { Audience = clientIds });
            return new GoogleUser(payload.Subject, payload.Email, payload.EmailVerified, payload.Name ?? payload.Email);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning(ex, "Rejected Google id token.");
            return null;
        }
    }
}
