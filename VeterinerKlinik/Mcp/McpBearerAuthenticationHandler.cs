using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Mcp
{
    public static class McpAuthDefaults
    {
        public const string AuthenticationScheme = "McpBearer";
        public const string PolicyName = "McpYetkiliErisim";
    }

    public class McpBearerAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMcpTokenService tokenService,
        UserManager<ApplicationUser> userManager)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        // Authorization: Bearer <token> veya X-Api-Key başlığından MCP istemcisini doğrular.
        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? token = null;

            var authHeader = Request.Headers.Authorization.ToString();
            if (!string.IsNullOrWhiteSpace(authHeader) &&
                authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = authHeader["Bearer ".Length..].Trim();
            }
            else if (Request.Headers.TryGetValue("X-Api-Key", out var apiKeyHeader))
            {
                token = apiKeyHeader.ToString().Trim();
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                return AuthenticateResult.NoResult();
            }

            var userId = tokenService.ValidateAndGetUserId(token);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş MCP erişim anahtarı.");
            }

            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return AuthenticateResult.Fail("Kullanıcı bulunamadı.");
            }

            var roles = await userManager.GetRolesAsync(user);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
                new(ClaimTypes.Email, user.Email ?? string.Empty)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }

        // Anahtar eksik veya geçersiz olduğunda standart 401 Bearer yanıt başlığını döndürür.
        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer realm=\"SakaVet MCP\"";
            return Task.CompletedTask;
        }
    }
}
