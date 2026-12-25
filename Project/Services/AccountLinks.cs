using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Project.Models;

namespace Project.Services
{
    public enum AccountLink
    {
        ConfirmEmail,
        ResetPassword
    }

    /// <summary>
    /// The links in account emails. Each one is encrypted, expires, and stops working when the user's
    /// security stamp changes, so nothing has to be stored.
    /// </summary>
    public class AccountLinks
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IDataProtectionProvider _protection;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _http;
        private readonly TimeProvider _clock;

        public AccountLinks(
            VelsoirLeGoutContext context,
            IDataProtectionProvider protection,
            IConfiguration configuration,
            IHttpContextAccessor http,
            TimeProvider clock)
        {
            _context = context;
            _protection = protection;
            _configuration = configuration;
            _http = http;
            _clock = clock;
        }

        public string Create(AccountLink link, User user)
        {
            var lifetime = link == AccountLink.ResetPassword ? TimeSpan.FromHours(1) : TimeSpan.FromHours(24);
            long expires = _clock.GetUtcNow().Add(lifetime).ToUnixTimeSeconds();
            string token = Protector(link).Protect($"{user.UserId}|{user.SecurityStamp}|{expires}");

            return $"{SiteUrl()}/Account/{link}?token={Uri.EscapeDataString(token)}";
        }

        /// <returns>Null when the link is wrong, expired, already used or for an account that is switched off.</returns>
        public async Task<User?> FindUserAsync(AccountLink link, string? token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return null;
            }

            string[] parts;

            try
            {
                parts = Protector(link).Unprotect(token).Split('|');
            }
            catch (CryptographicException)
            {
                return null;
            }

            int userId = int.Parse(parts[0]);
            var stamp = Guid.Parse(parts[1]);

            if (_clock.GetUtcNow().ToUnixTimeSeconds() > long.Parse(parts[2]))
            {
                return null;
            }

            return await _context.Users.SingleOrDefaultAsync(u =>
                u.UserId == userId && u.SecurityStamp == stamp && u.IsActive);
        }

        // A separate purpose per link, so a confirmation link can never reset a password.
        private IDataProtector Protector(AccountLink link) => _protection.CreateProtector($"Velsoir.Account.{link}");

        // The visitor chooses the Host header, so it is trusted only on a developer's own computer,
        // where Program.cs allows SiteUrl to be missing.
        private string SiteUrl()
        {
            if (_configuration["SiteUrl"] is { Length: > 0 } siteUrl)
            {
                return siteUrl.TrimEnd('/');
            }

            var request = _http.HttpContext!.Request;
            return $"{request.Scheme}://{request.Host}";
        }
    }
}
