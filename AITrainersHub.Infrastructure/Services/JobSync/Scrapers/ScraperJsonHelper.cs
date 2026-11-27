using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AITrainersHub.Infrastructure.Services.JobSync.Scrapers
{
    /// <summary>
    /// Shared, defensive JSON/HTML helpers used by the scraper strategies. The
    /// helpers never throw for malformed payloads; callers receive null or an
    /// empty collection instead.
    /// </summary>
    internal static class ScraperJsonHelper
    {
        private static readonly Regex HtmlTagRegex = new(
            "<[^>]*>",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex WhitespaceRegex = new(
            @"\s+",
            RegexOptions.Compiled);

        private static readonly Regex JsonLdScriptRegex = new(
            @"<script[^>]*type\s*=\s*[""']application/ld\+json[""'][^>]*>(?<json>.*?)</script>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

        private static readonly Regex NextDataScriptRegex = new(
            @"<script[^>]*id\s*=\s*[""']__NEXT_DATA__[""'][^>]*>(?<json>.*?)</script>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

        private static readonly Regex NumberRegex = new(
            @"\d+(?:[.,]\d+)*",
            RegexOptions.Compiled);

        private static readonly Regex AlphabeticWordRegex = new(
            @"\p{L}{2,}",
            RegexOptions.Compiled);

        private static readonly Regex YearlyPayRegex = new(
            @"(?:per\s*(?:year|annum)|/\s*(?:year|yr)\b|\bannual(?:ly)?\b|\byearly\b|\byr\b)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex AnnualAmountRegex = new(
            @"\d[\d,.]*\s*[kKmM]\b",
            RegexOptions.Compiled);

        private static readonly Regex PayRangeRegex = new(
            @"(?<currency>[$€£]|USD|EUR|GBP|CAD|AUD)?\s*(?<min>\d[\d,]*(?:\.\d+)?)\s*(?<minSuffix>[KkMm])?(?:\s*(?:/|per)\s*(?<minUnit>hour|hr|year|yr|month|annum|day|week))?\s*(?:-|–|—|to)\s*(?<currency2>[$€£]|USD|EUR|GBP|CAD|AUD)?\s*(?<max>\d[\d,]*(?:\.\d+)?)\s*(?<maxSuffix>[KkMm])?(?:\s*(?:/|per)\s*(?<unit>hour|hr|year|yr|month|annum|day|week))?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex PaySingleRegex = new(
            @"(?<currency>[$€£]|USD|EUR|GBP|CAD|AUD)?\s*(?<amount>\d[\d,]*(?:\.\d+)?)\s*(?<amountSuffix>[KkMm])?(?:\s*(?:/|per)\s*(?<unit>hour|hr|year|yr|month|annum|day|week))?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly HashSet<string> GenericJobPaths = new(StringComparer.OrdinalIgnoreCase)
        {
            "job",
            "jobs",
            "career",
            "careers",
            "position",
            "positions",
            "opening",
            "openings",
            "opportunities",
            "apply"
        };

        private static readonly string[] LocationPropertyNames =
        {
            "locationName",
            "location",
            "jobLocation",
            "workLocation",
            "primaryLocation",
            "city"
        };

        private static readonly string[] ApplyUrlPropertyNames =
        {
            "applyUrl",
            "hostedUrl",
            "jobUrl",
            "url",
            "absolute_url",
            "link",
            "permalink",
            "applyLink",
            "applicationUrl"
        };

        private static readonly string[] TitlePropertyNames =
        {
            "title",
            "name",
            "jobTitle",
            "role",
            "position"
        };

        private static readonly string[] DescriptionPropertyNames =
        {
            "descriptionHtml",
            "description",
            "jobDescription",
            "content",
            "descriptionPlain",
            "summary",
            "shortDescription"
        };

        private static readonly string[] DatePropertyNames =
        {
            "postedAt",
            "createdAt",
            "publishedAt",
            "publishedDate",
            "datePosted",
            "datePublished",
            "published_at",
            "created_at",
            "updatedAt",
            "updated_at"
        };

        public static string StripHtml(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var decoded = WebUtility.HtmlDecode(value);
            var withoutTags = HtmlTagRegex.Replace(decoded, " ");
            return WhitespaceRegex.Replace(withoutTags, " ").Trim();
        }

        public static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var trimmed = value.Trim();

            if (maxLength <= 0 || trimmed.Length <= maxLength)
            {
                return trimmed;
            }

            return trimmed[..maxLength].TrimEnd();
        }

        public static bool TryGetProperty(
            JsonElement element,
            string propertyName,
            out JsonElement value)
        {
            value = default;

            if (element.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (element.TryGetProperty(propertyName, out value))
            {
                return true;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            return false;
        }

        public static string? GetString(JsonElement element, params string[] propertyNames)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var propertyName in propertyNames)
            {
                if (!TryGetProperty(element, propertyName, out var property))
                {
                    continue;
                }

                var value = ReadScalar(property);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }

                if (property.ValueKind == JsonValueKind.Object)
                {
                    foreach (var nestedName in new[] { "value", "name", "text", "label", "title" })
                    {
                        if (TryGetProperty(property, nestedName, out var nested))
                        {
                            var nestedValue = ReadScalar(nested);

                            if (!string.IsNullOrWhiteSpace(nestedValue))
                            {
                                return nestedValue.Trim();
                            }
                        }
                    }
                }

                if (property.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in property.EnumerateArray())
                    {
                        var itemValue = ReadScalar(item);

                        if (!string.IsNullOrWhiteSpace(itemValue))
                        {
                            return itemValue.Trim();
                        }

                        if (item.ValueKind == JsonValueKind.Object)
                        {
                            foreach (var nestedName in new[] { "value", "name", "text", "label", "title" })
                            {
                                if (TryGetProperty(item, nestedName, out var nested))
                                {
                                    var nestedValue = ReadScalar(nested);

                                    if (!string.IsNullOrWhiteSpace(nestedValue))
                                    {
                                        return nestedValue.Trim();
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return null;
        }

        public static string? GetTextString(JsonElement element, params string[] propertyNames)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var propertyName in propertyNames)
            {
                if (!TryGetProperty(element, propertyName, out var property))
                {
                    continue;
                }

                var value = ReadStringScalar(property);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }

                if (property.ValueKind == JsonValueKind.Object)
                {
                    foreach (var nestedName in new[] { "value", "name", "text", "label", "title" })
                    {
                        if (TryGetProperty(property, nestedName, out var nested))
                        {
                            var nestedValue = ReadStringScalar(nested);

                            if (!string.IsNullOrWhiteSpace(nestedValue))
                            {
                                return nestedValue.Trim();
                            }
                        }
                    }
                }

                if (property.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in property.EnumerateArray())
                    {
                        var itemValue = ReadStringScalar(item);

                        if (!string.IsNullOrWhiteSpace(itemValue))
                        {
                            return itemValue.Trim();
                        }

                        if (item.ValueKind == JsonValueKind.Object)
                        {
                            foreach (var nestedName in new[] { "value", "name", "text", "label", "title" })
                            {
                                if (TryGetProperty(item, nestedName, out var nested))
                                {
                                    var nestedValue = ReadStringScalar(nested);

                                    if (!string.IsNullOrWhiteSpace(nestedValue))
                                    {
                                        return nestedValue.Trim();
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return null;
        }

        public static decimal? GetDecimal(JsonElement element, params string[] propertyNames)
            => ParseDecimal(GetString(element, propertyNames));

        public static decimal? ParseDecimal(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var cleaned = new string(value
                .Where(character => char.IsDigit(character) || character == '.' || character == '-' || character == ',')
                .ToArray())
                .Replace(",", string.Empty);

            return decimal.TryParse(
                cleaned,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var result)
                ? result
                : null;
        }

        public static DateTime? GetDate(JsonElement element, params string[] propertyNames)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var propertyName in propertyNames)
            {
                if (!TryGetProperty(element, propertyName, out var property))
                {
                    continue;
                }

                if (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var unixValue))
                {
                    return FromUnixTimestamp(unixValue);
                }

                if (property.ValueKind == JsonValueKind.String)
                {
                    var parsed = ParseDate(property.GetString());
                    if (parsed.HasValue)
                    {
                        return parsed;
                    }
                }
            }

            return null;
        }

        public static DateTime? ParseDate(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var unixValue))
            {
                return FromUnixTimestamp(unixValue);
            }

            if (DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
            {
                return parsed.UtcDateTime;
            }

            return null;
        }

        public static bool IsValidJobTitle(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return false;
            }

            var trimmed = title.Trim();

            if (trimmed.Length < 5 || trimmed.Length > 300)
            {
                return false;
            }

            if (!trimmed.Any(char.IsLetter))
            {
                return false;
            }

            // Require at least one real word. This rejects numeric badges and
            // symbol-only values while still accepting titles such as
            // "C++ Developer" or "R Programmer".
            return AlphabeticWordRegex.IsMatch(trimmed);
        }

        public static bool IsValidDescription(string? description)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                return false;
            }

            var trimmed = description.Trim();

            return trimmed.Length >= 40
                && trimmed.Any(char.IsLetter)
                && AlphabeticWordRegex.IsMatch(trimmed);
        }

        public static bool IsValidApplyUrl(string? value, string? externalJobId = null)
        {
            if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                string.IsNullOrWhiteSpace(uri.Host))
            {
                return false;
            }

            var path = uri.AbsolutePath.Trim('/');

            if (string.IsNullOrWhiteSpace(path))
            {
                // A bare domain is a board landing page, never an individual
                // job posting.
                return false;
            }

            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length == 1 &&
                string.IsNullOrWhiteSpace(uri.Query) &&
                GenericJobPaths.Contains(segments[0]))
            {
                // Provider payloads sometimes expose only a generic /jobs
                // index URL. It may only pass when the provider supplies a real
                // external posting id that makes the row unique.
                return IsMeaningfulExternalJobId(externalJobId);
            }

            return true;
        }

        public static bool IsValidHourlyRate(decimal? value)
            => value is >= 3m and <= 1000m;

        public static bool LooksLikeYearlyPay(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return YearlyPayRegex.IsMatch(value) || AnnualAmountRegex.IsMatch(value);
        }

        public static string? NormalizePayRange(string? payText)
        {
            if (string.IsNullOrWhiteSpace(payText))
            {
                return null;
            }

            var decoded = WebUtility.HtmlDecode(payText);
            var compact = WhitespaceRegex.Replace(decoded, " ").Trim();

            if (compact.Length == 0)
            {
                return null;
            }

            string? formatted = null;
            var range = PayRangeRegex.Match(compact);
            var rangeUnit = !string.IsNullOrWhiteSpace(range.Groups["unit"].Value)
                ? range.Groups["unit"].Value
                : range.Groups["minUnit"].Value;

            if (range.Success &&
                HasPaySignal(
                    range.Groups["currency"].Value,
                    range.Groups["currency2"].Value,
                    compact,
                    range.Groups["minSuffix"].Value,
                    range.Groups["maxSuffix"].Value,
                    rangeUnit))
            {
                var minimumText = FormatPayAmount(
                    range.Groups["min"].Value,
                    range.Groups["minSuffix"].Value);
                var maximumText = FormatPayAmount(
                    range.Groups["max"].Value,
                    range.Groups["maxSuffix"].Value);
                var minimumValue = ParsePayAmount(
                    range.Groups["min"].Value,
                    range.Groups["minSuffix"].Value) ?? 0m;
                var maximumValue = ParsePayAmount(
                    range.Groups["max"].Value,
                    range.Groups["maxSuffix"].Value) ?? minimumValue;
                var currency = ResolveCurrencySymbol(
                    range.Groups["currency"].Value,
                    range.Groups["currency2"].Value,
                    compact);
                var unit = ResolvePayUnit(
                    rangeUnit,
                    compact,
                    range.Groups["minSuffix"].Value,
                    range.Groups["maxSuffix"].Value,
                    Math.Max(minimumValue, maximumValue));

                formatted = string.Equals(minimumText, maximumText, StringComparison.Ordinal)
                    ? $"{currency}{minimumText}{unit}"
                    : $"{currency}{minimumText} - {currency}{maximumText}{unit}";
            }
            else
            {
                var single = PaySingleRegex.Match(compact);

                if (single.Success &&
                    HasPaySignal(
                        single.Groups["currency"].Value,
                        null,
                        compact,
                        single.Groups["amountSuffix"].Value,
                        null,
                        single.Groups["unit"].Value))
                {
                    var amountText = FormatPayAmount(
                        single.Groups["amount"].Value,
                        single.Groups["amountSuffix"].Value);
                    var amountValue = ParsePayAmount(
                        single.Groups["amount"].Value,
                        single.Groups["amountSuffix"].Value) ?? 0m;
                    var currency = ResolveCurrencySymbol(
                        single.Groups["currency"].Value,
                        null,
                        compact);
                    var unit = ResolvePayUnit(
                        single.Groups["unit"].Value,
                        compact,
                        single.Groups["amountSuffix"].Value,
                        null,
                        amountValue);

                    formatted = $"{currency}{amountText}{unit}";
                }
            }

            if (string.IsNullOrWhiteSpace(formatted))
            {
                return null;
            }

            return Truncate(WhitespaceRegex.Replace(formatted, " ").Trim(), 45);
        }

        public static decimal? ParseMaxHourlyRate(string? payText)
        {
            if (string.IsNullOrWhiteSpace(payText))
            {
                return null;
            }

            var normalized = payText.ToLowerInvariant();

            var isHourly = normalized.Contains("hour", StringComparison.Ordinal)
                || normalized.Contains("/hr", StringComparison.Ordinal)
                || normalized.Contains("per hr", StringComparison.Ordinal)
                || normalized.Contains("hourly", StringComparison.Ordinal)
                || normalized.Contains("ساعة", StringComparison.Ordinal)
                || normalized.Contains("ساعه", StringComparison.Ordinal);

            if (!isHourly || LooksLikeYearlyPay(payText))
            {
                return null;
            }

            decimal maximum = 0;

            foreach (Match match in NumberRegex.Matches(normalized))
            {
                var raw = match.Value.Replace(",", string.Empty);

                if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                {
                    continue;
                }

                if (number >= 3m && number <= 1000m && number > maximum)
                {
                    maximum = number;
                }
            }

            return maximum > 0 ? Math.Round(maximum, 2) : null;
        }

        public static IReadOnlyList<JsonElement> FindJobObjects(JsonElement root, int maxResults = 300)
        {
            var results = new List<JsonElement>();
            var stack = new Stack<(JsonElement Element, int Depth)>();
            stack.Push((root, 0));

            var visited = 0;

            while (stack.Count > 0 && results.Count < maxResults && visited < 30000)
            {
                var (current, depth) = stack.Pop();
                visited++;

                if (depth > 30)
                {
                    continue;
                }

                switch (current.ValueKind)
                {
                    case JsonValueKind.Array:
                        for (var index = current.GetArrayLength() - 1; index >= 0; index--)
                        {
                            stack.Push((current[index], depth + 1));
                        }

                        break;

                    case JsonValueKind.Object:
                        if (LooksLikeJob(current))
                        {
                            results.Add(current);
                            break;
                        }

                        foreach (var property in current.EnumerateObject())
                        {
                            if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                            {
                                stack.Push((property.Value, depth + 1));
                            }
                        }

                        break;
                }
            }

            return results;
        }

        public static IReadOnlyList<ScrapedJobRaw> ExtractJobsFromJsonRoot(
            JsonElement root,
            Uri? baseUri)
        {
            var jobs = new List<ScrapedJobRaw>();

            foreach (var element in FindJobObjects(root))
            {
                var job = TryMapJobObject(element, baseUri);

                if (job is not null)
                {
                    jobs.Add(job);
                }
            }

            return jobs;
        }

        public static IReadOnlyList<ScrapedJobRaw> ExtractJsonLdJobs(string html, Uri? baseUri)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return Array.Empty<ScrapedJobRaw>();
            }

            var jobs = new List<ScrapedJobRaw>();

            foreach (Match match in JsonLdScriptRegex.Matches(html))
            {
                var json = WebUtility.HtmlDecode(match.Groups["json"].Value).Trim();

                if (string.IsNullOrWhiteSpace(json))
                {
                    continue;
                }

                try
                {
                    using var document = JsonDocument.Parse(json);

                    foreach (var node in EnumerateJsonLdNodes(document.RootElement))
                    {
                        if (!IsJobPosting(node))
                        {
                            continue;
                        }

                        var job = MapJsonLdJob(node, baseUri);

                        if (job is not null)
                        {
                            jobs.Add(job);
                        }
                    }
                }
                catch (JsonException)
                {
                    // The block is not valid JSON; skip it and continue with the
                    // remaining JSON-LD blocks.
                }
            }

            return jobs;
        }

        public static IReadOnlyList<ScrapedJobRaw> ExtractNextDataJobs(string html, Uri? baseUri)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return Array.Empty<ScrapedJobRaw>();
            }

            var match = NextDataScriptRegex.Match(html);

            if (!match.Success)
            {
                return Array.Empty<ScrapedJobRaw>();
            }

            var json = WebUtility.HtmlDecode(match.Groups["json"].Value).Trim();

            if (string.IsNullOrWhiteSpace(json))
            {
                return Array.Empty<ScrapedJobRaw>();
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                return ExtractJobsFromJsonRoot(document.RootElement, baseUri);
            }
            catch (JsonException)
            {
                return Array.Empty<ScrapedJobRaw>();
            }
        }

        public static ScrapedJobRaw? TryMapJobObject(JsonElement element, Uri? baseUri)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var title = Truncate(GetTextString(element, TitlePropertyNames), 250);

            if (!IsValidJobTitle(title))
            {
                return null;
            }

            var externalJobId = GetString(
                element,
                "id",
                "jobId",
                "externalId",
                "uuid",
                "slug",
                "identifier",
                "key");

            var applyUrl = ResolveUrl(GetTextString(element, ApplyUrlPropertyNames), baseUri);

            if (string.IsNullOrWhiteSpace(applyUrl))
            {
                applyUrl = ResolveUrl(externalJobId, baseUri);
            }

            if (!IsValidApplyUrl(applyUrl, externalJobId))
            {
                return null;
            }

            var description = GetTextString(element, DescriptionPropertyNames)?.Trim() ?? string.Empty;

            if (!IsValidDescription(StripHtml(description)))
            {
                return null;
            }

            var location = Truncate(GetLocation(element) ?? "Remote", 150);
            var postedAt = GetDate(element, DatePropertyNames) ?? DateTime.UtcNow;
            var payText = NormalizePayRange(GetPayText(element));
            var maxHourlyRate = GetMaxHourlyRate(element, payText);
            var tags = GetTags(element, "skills", "tags", "requirements", "qualifications", "specialties");

            if (string.IsNullOrWhiteSpace(externalJobId))
            {
                externalJobId = StableId(title, applyUrl);
            }

            return new ScrapedJobRaw(
                Truncate(externalJobId, 200),
                title,
                description,
                location,
                Truncate(applyUrl, 1000),
                postedAt,
                Truncate(payText, 45),
                maxHourlyRate,
                tags);
        }

        public static string? GetPayText(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var propertyName in new[]
                     {
                         "payRange",
                         "salaryRangeText",
                         "salaryRange",
                         "compensationTierSummary",
                         "scrapeableCompensationSalarySummary",
                         "compensation",
                         "baseSalary",
                         "salary",
                         "rate",
                         "payRate",
                         "hourlyRate"
                     })
            {
                if (!TryGetProperty(element, propertyName, out var property))
                {
                    continue;
                }

                var text = DescribePay(property);

                if (!string.IsNullOrWhiteSpace(text))
                {
                    return Truncate(text, 500);
                }
            }

            return null;
        }

        public static decimal? GetMaxHourlyRate(JsonElement element, string? payText)
        {
            var direct = GetDecimal(
                element,
                "maxHourlyRate",
                "hourlyRateMax",
                "rateMax",
                "maxRate",
                "hourlyRate",
                "rate",
                "payRate",
                "hourlyRateUsd");

            if (IsValidHourlyRate(direct) && !LooksLikeYearlyPay(payText))
            {
                return Math.Round(direct!.Value, 2);
            }

            return ParseMaxHourlyRate(payText);
        }

        public static IReadOnlyList<string> GetTags(
            JsonElement element,
            params string[] additionalPropertyNames)
        {
            var tags = new List<string>();

            if (element.ValueKind != JsonValueKind.Object)
            {
                return tags;
            }

            foreach (var propertyName in additionalPropertyNames)
            {
                if (TryGetProperty(element, propertyName, out var property))
                {
                    CollectStrings(property, tags);
                }
            }

            foreach (var propertyName in new[]
                     {
                         "department",
                         "team",
                         "employmentType",
                         "commitment",
                         "category",
                         "categories",
                         "occupationalCategory"
                     })
            {
                if (!TryGetProperty(element, propertyName, out var property))
                {
                    continue;
                }

                var value = ReadScalar(property);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    tags.Add(value);
                }
            }

            return tags
                .Select(tag => Truncate(tag, 60))
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(20)
                .ToList();
        }

        public static string StableId(string? title, string? applyUrl)
        {
            var source = $"{title}|{applyUrl}";
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(source));
            return "auto-" + Convert.ToHexString(hash)[..24].ToLowerInvariant();
        }

        public static bool IsJsonContent(string? mediaType, string content)
        {
            if (!string.IsNullOrWhiteSpace(mediaType) &&
                mediaType.Contains("json", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var trimmed = content.TrimStart();

            return trimmed.StartsWith('{') || trimmed.StartsWith('[');
        }

        public static string? ResolveUrl(string? value, Uri? baseUri)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();

            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute) &&
                (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
            {
                return absolute.ToString();
            }

            if (baseUri is not null &&
                Uri.TryCreate(baseUri, trimmed, out var combined) &&
                (combined.Scheme == Uri.UriSchemeHttp || combined.Scheme == Uri.UriSchemeHttps))
            {
                return combined.ToString();
            }

            return null;
        }

        private static string? ReadStringScalar(JsonElement element)
            => element.ValueKind == JsonValueKind.String ? element.GetString() : null;

        private static string? ReadScalar(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number => element.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null
            };
        }

        private static bool IsMeaningfulExternalJobId(string? externalJobId)
        {
            if (string.IsNullOrWhiteSpace(externalJobId))
            {
                return false;
            }

            var trimmed = externalJobId.Trim();

            return trimmed.Length >= 4
                && !trimmed.StartsWith("auto-", StringComparison.OrdinalIgnoreCase)
                && trimmed.Any(char.IsLetterOrDigit);
        }

        private static bool HasPaySignal(
            string? firstCurrency,
            string? secondCurrency,
            string text,
            string? firstSuffix,
            string? secondSuffix,
            string? unit)
        {
            return !string.IsNullOrWhiteSpace(firstCurrency)
                || !string.IsNullOrWhiteSpace(secondCurrency)
                || text.Contains('$')
                || text.Contains('€')
                || text.Contains('£')
                || text.Contains("USD", StringComparison.OrdinalIgnoreCase)
                || text.Contains("EUR", StringComparison.OrdinalIgnoreCase)
                || text.Contains("GBP", StringComparison.OrdinalIgnoreCase)
                || text.Contains("CAD", StringComparison.OrdinalIgnoreCase)
                || text.Contains("AUD", StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrWhiteSpace(firstSuffix)
                || !string.IsNullOrWhiteSpace(secondSuffix)
                || !string.IsNullOrWhiteSpace(unit);
        }

        private static string FormatPayAmount(string value, string? suffix)
        {
            var normalized = value.Replace(",", string.Empty).Trim();

            if (decimal.TryParse(
                    normalized,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var parsed))
            {
                normalized = parsed.ToString("#,##0.##", CultureInfo.InvariantCulture);
            }

            return string.IsNullOrWhiteSpace(suffix)
                ? normalized
                : normalized + suffix.Trim().ToUpperInvariant();
        }

        private static decimal? ParsePayAmount(string value, string? suffix)
        {
            var normalized = value.Replace(",", string.Empty).Trim();

            if (!decimal.TryParse(
                    normalized,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var parsed))
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(suffix))
            {
                return parsed;
            }

            return suffix.Trim().ToUpperInvariant() switch
            {
                "K" => parsed * 1_000m,
                "M" => parsed * 1_000_000m,
                _ => parsed
            };
        }

        private static string ResolveCurrencySymbol(
            string? firstCurrency,
            string? secondCurrency,
            string text)
        {
            var raw = !string.IsNullOrWhiteSpace(firstCurrency)
                ? firstCurrency
                : secondCurrency;

            if (string.IsNullOrWhiteSpace(raw))
            {
                if (text.Contains('$'))
                {
                    raw = "$";
                }
                else if (text.Contains('€'))
                {
                    raw = "€";
                }
                else if (text.Contains('£'))
                {
                    raw = "£";
                }
                else if (text.Contains("EUR", StringComparison.OrdinalIgnoreCase))
                {
                    raw = "EUR";
                }
                else if (text.Contains("GBP", StringComparison.OrdinalIgnoreCase))
                {
                    raw = "GBP";
                }
                else if (text.Contains("CAD", StringComparison.OrdinalIgnoreCase))
                {
                    raw = "CAD";
                }
                else if (text.Contains("AUD", StringComparison.OrdinalIgnoreCase))
                {
                    raw = "AUD";
                }
                else
                {
                    raw = "$";
                }
            }

            return raw.Trim().ToUpperInvariant() switch
            {
                "USD" or "$" => "$",
                "EUR" or "€" => "€",
                "GBP" or "£" => "£",
                "CAD" => "CAD ",
                "AUD" => "AUD ",
                _ => raw.Trim() + " "
            };
        }

        private static string ResolvePayUnit(
            string? unit,
            string text,
            string? firstSuffix,
            string? secondSuffix,
            decimal maximumValue)
        {
            var normalizedUnit = unit?.Trim().ToLowerInvariant() ?? string.Empty;

            if (normalizedUnit.Length > 0)
            {
                return normalizedUnit switch
                {
                    "hour" or "hr" => " / hour",
                    "year" or "yr" or "annum" => " / yr",
                    "month" => " / month",
                    "week" => " / week",
                    "day" => " / day",
                    _ => $" / {normalizedUnit}"
                };
            }

            if (!string.IsNullOrWhiteSpace(firstSuffix) ||
                !string.IsNullOrWhiteSpace(secondSuffix))
            {
                return " / yr";
            }

            var lower = text.ToLowerInvariant();

            if (lower.Contains("hour", StringComparison.Ordinal) ||
                lower.Contains("/hr", StringComparison.Ordinal) ||
                lower.Contains("hourly", StringComparison.Ordinal))
            {
                return " / hour";
            }

            if (lower.Contains("year", StringComparison.Ordinal) ||
                lower.Contains("annual", StringComparison.Ordinal) ||
                lower.Contains("annum", StringComparison.Ordinal) ||
                lower.Contains("/yr", StringComparison.Ordinal))
            {
                return " / yr";
            }

            if (lower.Contains("month", StringComparison.Ordinal))
            {
                return " / month";
            }

            if (lower.Contains("week", StringComparison.Ordinal))
            {
                return " / week";
            }

            if (lower.Contains("day", StringComparison.Ordinal))
            {
                return " / day";
            }

            return maximumValue >= 1000m ? " / yr" : string.Empty;
        }

        private static DateTime? FromUnixTimestamp(double value)
        {
            try
            {
                return value > 1_000_000_000_000d
                    ? DateTimeOffset.FromUnixTimeMilliseconds((long)value).UtcDateTime
                    : DateTimeOffset.FromUnixTimeSeconds((long)value).UtcDateTime;
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        private static string? GetLocation(JsonElement element)
        {
            var direct = GetString(element, LocationPropertyNames);

            if (!string.IsNullOrWhiteSpace(direct))
            {
                return direct;
            }

            foreach (var propertyName in new[] { "jobLocation", "location", "primaryLocation", "workLocation" })
            {
                if (!TryGetProperty(element, propertyName, out var location))
                {
                    continue;
                }

                var locationText = GetLocationNode(location);

                if (!string.IsNullOrWhiteSpace(locationText))
                {
                    return locationText;
                }
            }

            if (TryGetProperty(element, "remote", out var remote) &&
                remote.ValueKind == JsonValueKind.True)
            {
                return "Remote";
            }

            var workplaceType = GetString(element, "workplaceType", "workplace", "remoteType");

            if (!string.IsNullOrWhiteSpace(workplaceType))
            {
                return workplaceType;
            }

            return null;
        }

        private static string? GetLocationNode(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    return element.GetString();

                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        var text = GetLocationNode(item);

                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            return text;
                        }
                    }

                    return null;

                case JsonValueKind.Object:
                    var direct = GetString(
                        element,
                        "name",
                        "addressLocality",
                        "city",
                        "addressRegion",
                        "region",
                        "addressCountry",
                        "country");

                    if (!string.IsNullOrWhiteSpace(direct))
                    {
                        return direct;
                    }

                    if (TryGetProperty(element, "address", out var address))
                    {
                        return GetString(
                            address,
                            "addressLocality",
                            "city",
                            "addressRegion",
                            "region",
                            "addressCountry",
                            "country",
                            "name");
                    }

                    return null;

                default:
                    return null;
            }
        }

        private static bool LooksLikeJob(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var title = GetTextString(element, TitlePropertyNames);

            if (!IsValidJobTitle(title))
            {
                return false;
            }

            var description = GetTextString(element, DescriptionPropertyNames);
            var applyUrl = GetTextString(element, ApplyUrlPropertyNames);
            var payText = GetPayText(element);

            return IsValidDescription(StripHtml(description))
                || IsValidApplyUrl(applyUrl)
                || !string.IsNullOrWhiteSpace(payText);
        }

        private static IEnumerable<JsonElement> EnumerateJsonLdNodes(JsonElement root)
        {
            if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in root.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        yield return item;
                    }
                }

                yield break;
            }

            if (root.ValueKind != JsonValueKind.Object)
            {
                yield break;
            }

            if (TryGetProperty(root, "@graph", out var graph) &&
                graph.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in graph.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        yield return item;
                    }
                }
            }

            yield return root;
        }

        private static bool IsJobPosting(JsonElement element)
        {
            if (!TryGetProperty(element, "@type", out var type))
            {
                return false;
            }

            if (type.ValueKind == JsonValueKind.String)
            {
                return string.Equals(type.GetString(), "JobPosting", StringComparison.OrdinalIgnoreCase);
            }

            if (type.ValueKind == JsonValueKind.Array)
            {
                return type.EnumerateArray().Any(item =>
                    item.ValueKind == JsonValueKind.String &&
                    string.Equals(item.GetString(), "JobPosting", StringComparison.OrdinalIgnoreCase));
            }

            return false;
        }

        private static ScrapedJobRaw? MapJsonLdJob(JsonElement element, Uri? baseUri)
        {
            var title = Truncate(GetTextString(element, TitlePropertyNames), 250);

            if (!IsValidJobTitle(title))
            {
                return null;
            }

            var identifier = GetString(element, "identifier", "jobId", "id");
            var applyUrl = ResolveUrl(GetTextString(element, ApplyUrlPropertyNames), baseUri);

            if (!IsValidApplyUrl(applyUrl, identifier))
            {
                return null;
            }

            var description = GetTextString(element, DescriptionPropertyNames)?.Trim() ?? string.Empty;

            if (!IsValidDescription(StripHtml(description)))
            {
                return null;
            }

            var location = Truncate(GetLocation(element) ?? "Remote", 150);
            var postedAt = GetDate(element, DatePropertyNames) ?? DateTime.UtcNow;
            var payText = NormalizePayRange(GetPayText(element));
            var maxHourlyRate = GetMaxHourlyRate(element, payText);
            var tags = GetTags(
                element,
                "skills",
                "qualifications",
                "occupationalCategory",
                "industry",
                "experienceRequirements",
                "educationRequirements");

            if (string.IsNullOrWhiteSpace(identifier))
            {
                identifier = StableId(title, applyUrl);
            }

            return new ScrapedJobRaw(
                Truncate(identifier, 200),
                title,
                description,
                location,
                Truncate(applyUrl, 1000),
                postedAt,
                Truncate(payText, 45),
                maxHourlyRate,
                tags);
        }

        private static string? DescribePay(
            JsonElement element,
            string? inheritedCurrency = null,
            string? inheritedUnit = null)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    return element.GetString();

                case JsonValueKind.Number:
                    return element.GetRawText();

                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        var text = DescribePay(item, inheritedCurrency, inheritedUnit);

                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            return text;
                        }
                    }

                    return null;

                case JsonValueKind.Object:
                    var currency = GetString(element, "currency", "currencyCode", "currencySymbol")
                        ?? inheritedCurrency;

                    var unit = GetString(element, "interval", "unitText", "period", "payPeriod", "frequency")
                        ?? inheritedUnit;

                    if (TryGetProperty(element, "value", out var value) &&
                        value.ValueKind == JsonValueKind.Object)
                    {
                        return DescribePay(value, currency, unit);
                    }

                    foreach (var propertyName in new[]
                             {
                                 "summary",
                                 "compensationTierSummary",
                                 "scrapeableCompensationSalarySummary",
                                 "payRange",
                                 "range",
                                 "text",
                                 "description",
                                 "formatted",
                                 "formattedValue"
                             })
                    {
                        if (!TryGetProperty(element, propertyName, out var textProperty))
                        {
                            continue;
                        }

                        var text = DescribePay(textProperty, currency, unit);

                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            return text;
                        }
                    }

                    var minimum = GetDecimal(element, "min", "minValue", "minimum", "from", "lowerBound");
                    var maximum = GetDecimal(element, "max", "maxValue", "maximum", "to", "upperBound");
                    var singleValue = GetDecimal(element, "value", "amount");

                    if (!minimum.HasValue && !maximum.HasValue && singleValue.HasValue)
                    {
                        minimum = singleValue;
                        maximum = singleValue;
                    }

                    if (!minimum.HasValue && !maximum.HasValue)
                    {
                        return null;
                    }

                    var resolvedMinimum = minimum ?? maximum ?? 0m;
                    var resolvedMaximum = maximum ?? minimum ?? 0m;
                    var formattedMinimum = FormatMoney(currency, resolvedMinimum);
                    var formattedMaximum = FormatMoney(currency, resolvedMaximum);
                    var unitSuffix = NormalizeUnit(unit);

                    return string.Equals(formattedMinimum, formattedMaximum, StringComparison.Ordinal)
                        ? $"{formattedMinimum}{unitSuffix}"
                        : $"{formattedMinimum} - {formattedMaximum}{unitSuffix}";

                default:
                    return null;
            }
        }

        private static string FormatMoney(string? currency, decimal value)
        {
            var normalizedCurrency = string.IsNullOrWhiteSpace(currency) ? "$" : currency.Trim();
            var formattedValue = value.ToString("0.##", CultureInfo.InvariantCulture);

            return normalizedCurrency is "$" or "€" or "£"
                ? $"{normalizedCurrency}{formattedValue}"
                : $"{normalizedCurrency} {formattedValue}";
        }

        private static string NormalizeUnit(string? unit)
        {
            if (string.IsNullOrWhiteSpace(unit))
            {
                return string.Empty;
            }

            var normalized = unit.Trim().ToLowerInvariant();

            if (normalized.Contains("hour", StringComparison.Ordinal) ||
                normalized.Contains("hr", StringComparison.Ordinal))
            {
                return " / hour";
            }

            if (normalized.Contains("year", StringComparison.Ordinal) ||
                normalized.Contains("annum", StringComparison.Ordinal))
            {
                return " / year";
            }

            if (normalized.Contains("month", StringComparison.Ordinal))
            {
                return " / month";
            }

            if (normalized.Contains("week", StringComparison.Ordinal))
            {
                return " / week";
            }

            if (normalized.Contains("day", StringComparison.Ordinal))
            {
                return " / day";
            }

            return $" / {unit.Trim()}";
        }

        private static void CollectStrings(JsonElement element, ICollection<string> target, int depth = 0)
        {
            if (depth > 3)
            {
                return;
            }

            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    var value = element.GetString();

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        target.Add(value);
                    }

                    break;

                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        CollectStrings(item, target, depth + 1);
                    }

                    break;

                case JsonValueKind.Object:
                    foreach (var propertyName in new[] { "name", "title", "value", "text", "label" })
                    {
                        if (!TryGetProperty(element, propertyName, out var property))
                        {
                            continue;
                        }

                        CollectStrings(property, target, depth + 1);
                        break;
                    }

                    break;
            }
        }
    }
}
