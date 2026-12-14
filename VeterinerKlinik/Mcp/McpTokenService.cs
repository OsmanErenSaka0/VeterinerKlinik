using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace VeterinerKlinik.Mcp
{
    public interface IMcpTokenService
    {
        string CreateToken(string userId, TimeSpan? gecerlilikSuresi = null);
        string? ValidateAndGetUserId(string token);
    }

    public class McpTokenService(IDataProtectionProvider dataProtectionProvider) : IMcpTokenService
    {
        private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("SakaVet.Mcp.BearerToken.v1");

        private sealed class TokenPayload
        {
            public string UserId { get; set; } = string.Empty;
            public DateTimeOffset ExpiresAtUtc { get; set; }
        }

        // Oturum açmış kullanıcı için kriptografik imzalı MCP Bearer anahtarı üretir.
        public string CreateToken(string userId, TimeSpan? gecerlilikSuresi = null)
        {
            var payload = new TokenPayload
            {
                UserId = userId,
                ExpiresAtUtc = DateTimeOffset.UtcNow.Add(gecerlilikSuresi ?? TimeSpan.FromDays(30))
            };

            var json = JsonSerializer.Serialize(payload);
            return _protector.Protect(json);
        }

        // Gelen MCP anahtarının imzasını ve süresini doğrulayıp kullanıcı kimliğini döndürür.
        public string? ValidateAndGetUserId(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            try
            {
                var json = _protector.Unprotect(token.Trim());
                var payload = JsonSerializer.Deserialize<TokenPayload>(json);
                if (payload == null || string.IsNullOrWhiteSpace(payload.UserId))
                {
                    return null;
                }

                if (payload.ExpiresAtUtc <= DateTimeOffset.UtcNow)
                {
                    return null;
                }

                return payload.UserId;
            }
            catch
            {
                return null;
            }
        }
    }
}
