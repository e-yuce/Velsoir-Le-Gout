using Microsoft.Extensions.Caching.Memory;

namespace Project.Services
{
    public class LoginAttemptService : ILoginAttemptService
    {
        private const int MaxFailedAttemptsPerAccountAndIp = 5;
        private const int MaxFailedAttemptsPerIp = 20;

        private static readonly TimeSpan AttemptWindow = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly IMemoryCache _cache;

        public LoginAttemptService(IMemoryCache cache)
        {
            _cache = cache;
        }

        public bool IsLocked(string email, string ipAddress, out string reason, out TimeSpan remainingTime)
        {
            string normalizedEmail = NormalizeEmail(email);
            string normalizedIp = NormalizeIp(ipAddress);

            if (IsKeyLocked(GetAccountIpLockKey(normalizedEmail, normalizedIp), out remainingTime))
            {
                reason = "Too many failed login attempts for this account.";
                return true;
            }

            if (IsKeyLocked(GetIpLockKey(normalizedIp), out remainingTime))
            {
                reason = "Too many failed login attempts from this device or network.";
                return true;
            }

            reason = string.Empty;
            remainingTime = TimeSpan.Zero;
            return false;
        }

        public int RecordFailedAttempt(
            string email,
            string ipAddress,
            out bool isNowLocked,
            out string reason,
            out TimeSpan remainingTime)
        {
            string normalizedEmail = NormalizeEmail(email);
            string normalizedIp = NormalizeIp(ipAddress);

            string accountIpAttemptKey = GetAccountIpAttemptKey(normalizedEmail, normalizedIp);
            string ipAttemptKey = GetIpAttemptKey(normalizedIp);

            int accountIpAttempts = IncrementAttemptCounter(accountIpAttemptKey);
            int ipAttempts = IncrementAttemptCounter(ipAttemptKey);

            if (accountIpAttempts >= MaxFailedAttemptsPerAccountAndIp)
            {
                LockKey(GetAccountIpLockKey(normalizedEmail, normalizedIp));

                isNowLocked = true;
                reason = "Too many failed login attempts for this account.";
                remainingTime = LockoutDuration;

                return accountIpAttempts;
            }

            if (ipAttempts >= MaxFailedAttemptsPerIp)
            {
                LockKey(GetIpLockKey(normalizedIp));

                isNowLocked = true;
                reason = "Too many failed login attempts from this device or network.";
                remainingTime = LockoutDuration;

                return accountIpAttempts;
            }

            isNowLocked = false;
            reason = string.Empty;
            remainingTime = TimeSpan.Zero;

            return accountIpAttempts;
        }

        public void ResetAttempts(string email, string ipAddress)
        {
            string normalizedEmail = NormalizeEmail(email);
            string normalizedIp = NormalizeIp(ipAddress);

            _cache.Remove(GetAccountIpAttemptKey(normalizedEmail, normalizedIp));
            _cache.Remove(GetIpAttemptKey(normalizedIp));
            _cache.Remove(GetAccountIpLockKey(normalizedEmail, normalizedIp));
        }

        private int IncrementAttemptCounter(string key)
        {
            int attempts = _cache.Get<int?>(key) ?? 0;
            attempts++;

            _cache.Set(
                key,
                attempts,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = AttemptWindow
                }
            );

            return attempts;
        }

        private void LockKey(string key)
        {
            DateTimeOffset lockUntil = DateTimeOffset.UtcNow.Add(LockoutDuration);

            _cache.Set(
                key,
                lockUntil,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = LockoutDuration
                }
            );
        }

        private bool IsKeyLocked(string key, out TimeSpan remainingTime)
        {
            DateTimeOffset? lockUntil = _cache.Get<DateTimeOffset?>(key);

            if (lockUntil == null)
            {
                remainingTime = TimeSpan.Zero;
                return false;
            }

            remainingTime = lockUntil.Value - DateTimeOffset.UtcNow;

            if (remainingTime <= TimeSpan.Zero)
            {
                _cache.Remove(key);
                remainingTime = TimeSpan.Zero;
                return false;
            }

            return true;
        }

        private static string NormalizeEmail(string email)
        {
            return string.IsNullOrWhiteSpace(email)
                ? "unknown"
                : email.Trim().ToLowerInvariant();
        }

        private static string NormalizeIp(string ipAddress)
        {
            return string.IsNullOrWhiteSpace(ipAddress)
                ? "unknown"
                : ipAddress.Trim();
        }

        private static string GetAccountIpAttemptKey(string email, string ipAddress)
        {
            return $"login-attempts:account-ip:{email}:{ipAddress}";
        }

        private static string GetIpAttemptKey(string ipAddress)
        {
            return $"login-attempts:ip:{ipAddress}";
        }

        private static string GetAccountIpLockKey(string email, string ipAddress)
        {
            return $"login-lock:account-ip:{email}:{ipAddress}";
        }

        private static string GetIpLockKey(string ipAddress)
        {
            return $"login-lock:ip:{ipAddress}";
        }
    }
}