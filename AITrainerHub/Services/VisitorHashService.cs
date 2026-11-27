using System.Security.Cryptography;
using System.Text;

namespace AITrainerHub.Services
{
    /// <summary>
    /// Produces a stable, privacy-safe visitor hash. A random HttpOnly cookie is
    /// issued on the first visit and only its SHA-256 hash is ever persisted.
    /// The hash is cached on the request so the middleware and controllers use
    /// the same value even on the request that issues the cookie.
    /// </summary>
    public static class VisitorHashService
    {
        public const string CookieName = "AIHub.VisitorId";

        private const string ItemsKey = "AIHub.VisitorHash";
        private const int TokenByteLength = 24;
        private const int MaxTokenLength = 128;

        public static string GetOrCreateVisitorHash(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            if (context.Items.TryGetValue(ItemsKey, out var cached) &&
                cached is string cachedHash &&
                cachedHash.Length > 0)
            {
                return cachedHash;
            }

            var token = context.Request.Cookies[CookieName];

            if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
            {
                token = GenerateToken();
                context.Response.Cookies.Append(
                    CookieName,
                    token,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        IsEssential = true,
                        SameSite = SameSiteMode.Lax,
                        Secure = context.Request.IsHttps,
                        Path = "/",
                        Expires = DateTimeOffset.UtcNow.AddDays(365)
                    });
            }

            var visitorHash = ComputeHash(token);
            context.Items[ItemsKey] = visitorHash;
            return visitorHash;
        }

        private static string GenerateToken()
            => Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenByteLength))
                .ToLowerInvariant();

        private static string ComputeHash(string value)
            => Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes($"AITrainersHub.Visitor::{value}")))
                .ToLowerInvariant();
    }
}
