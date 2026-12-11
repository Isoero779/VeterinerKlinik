using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Security
{
    public class ApiAnahtariAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "ApiAnahtari";
        private readonly UserManager<ApplicationUser> _userManager;

        public ApiAnahtariAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? token = null;

            if (Request.Headers.TryGetValue("X-Api-Key", out var apiKeyHeader))
            {
                token = apiKeyHeader.FirstOrDefault();
            }
            else if (Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                var raw = authHeader.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(raw) && raw.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    token = raw.Substring("Bearer ".Length).Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(token))
                return AuthenticateResult.NoResult();

            var user = await _userManager.Users.FirstOrDefaultAsync(u => u.ApiAnahtari == token);
            if (user == null)
                return AuthenticateResult.Fail("Geçersiz API anahtarı.");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty)
            };

            var roles = await _userManager.GetRolesAsync(user);
            foreach (var rol in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, rol));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return AuthenticateResult.Success(ticket);
        }
    }
}
