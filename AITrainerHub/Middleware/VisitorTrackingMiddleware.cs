using AITrainerHub.Services;
using AITrainersHub.Application.Features.Analytics.Commands;
using MediatR;

namespace AITrainerHub.Middleware
{
    /// <summary>
    /// Records a site visit for successful public page requests in the Users
    /// area. Static files, API/AJAX traffic, bots, and the Admin/Identity/Leader
    /// areas are ignored. Tracking failures are swallowed so analytics can never
    /// break or delay page rendering.
    /// </summary>
    public sealed class VisitorTrackingMiddleware
    {
        private static readonly PathString[] ExcludedPrefixes =
        {
            "/admin",
            "/identity",
            "/api",
            "/css",
            "/js",
            "/lib",
            "/images",
            "/fonts",
            "/health"
        };

        private static readonly string[] BotTokens =
        {
            "bot",
            "crawler",
            "spider",
            "slurp",
            "bingpreview",
            "facebookexternalhit",
            "whatsapp",
            "telegrambot",
            "headless",
            "lighthouse",
            "pingdom",
            "uptimerobot",
            "semrush",
            "ahrefs"
        };

        private readonly RequestDelegate _next;

        public VisitorTrackingMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IMediator mediator)
        {
            var shouldTrack = ShouldTrack(context);
            var visitorHash = shouldTrack
                ? VisitorHashService.GetOrCreateVisitorHash(context)
                : null;

            await _next(context);

            if (!shouldTrack || visitorHash is null)
            {
                return;
            }

            if (context.Response.StatusCode is < 200 or >= 300)
            {
                return;
            }

            var contentType = context.Response.ContentType;

            if (!string.IsNullOrWhiteSpace(contentType) &&
                !contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await mediator.Send(
                    new RecordSiteVisitCommand(visitorHash),
                    timeout.Token);
            }
            catch
            {
                // Analytics tracking is best-effort and must not affect rendering.
            }
        }

        private static bool ShouldTrack(HttpContext context)
        {
            var request = context.Request;

            if (!HttpMethods.IsGet(request.Method))
            {
                return false;
            }

            if (request.Headers.ContainsKey("X-Requested-With"))
            {
                return false;
            }

            if (request.Headers.Accept.ToString()
                .Contains("application/json", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (ExcludedPrefixes.Any(prefix => request.Path.StartsWithSegments(prefix)))
            {
                return false;
            }

            if (Path.HasExtension(request.Path.Value))
            {
                return false;
            }

            var area = context.GetRouteData().Values["area"]?.ToString();

            if (!string.IsNullOrWhiteSpace(area) &&
                !string.Equals(area, "Users", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var accept = request.Headers.Accept.ToString();

            if (!accept.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var userAgent = request.Headers.UserAgent.ToString();

            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return false;
            }

            return !BotTokens.Any(token =>
                userAgent.Contains(token, StringComparison.OrdinalIgnoreCase));
        }
    }
}
