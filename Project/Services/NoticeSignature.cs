using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Project.Services
{
    /// <summary>
    /// Signs and checks payment notices the way Standard Webhooks describes:
    /// https://github.com/standard-webhooks/standard-webhooks/blob/main/spec/standard-webhooks.md
    /// </summary>
    public static class NoticeSignature
    {
        public const string IdHeader = "webhook-id";
        public const string TimestampHeader = "webhook-timestamp";
        public const string SignatureHeader = "webhook-signature";

        /// <summary>Older notices are refused, so a copied one cannot be sent again later.</summary>
        public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

        private const string SecretPrefix = "whsec_";

        public static string NewSecret() => SecretPrefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        public static string Sign(string secret, string id, long timestamp, byte[] body)
        {
            byte[] key = Convert.FromBase64String(secret[SecretPrefix.Length..]);
            byte[] signed = [.. Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{id}.{timestamp}.")), .. body];

            return "v1," + Convert.ToBase64String(HMACSHA256.HashData(key, signed));
        }

        /// <param name="signatures">One or more, separated by spaces.</param>
        /// <param name="body">Exactly as received. Parsing it first could change it.</param>
        public static bool IsValid(
            string secret, string? id, string? timestamp, string? signatures, byte[] body, DateTimeOffset now)
        {
            if (string.IsNullOrEmpty(id) ||
                id.Contains('.') ||
                string.IsNullOrEmpty(signatures) ||
                !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out long sentAt) ||
                Math.Abs(now.ToUnixTimeSeconds() - sentAt) > Tolerance.TotalSeconds)
            {
                return false;
            }

            byte[] expected = Encoding.UTF8.GetBytes(Sign(secret, id, sentAt, body));

            return signatures.Split(' ').Any(signature =>
                CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(signature), expected));
        }
    }
}
