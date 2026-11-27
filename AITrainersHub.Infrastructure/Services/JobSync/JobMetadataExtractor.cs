using System.Net;
using System.Text.RegularExpressions;
using AITrainersHub.Infrastructure.Services.JobSync.Scrapers;

namespace AITrainersHub.Infrastructure.Services.JobSync
{
    /// <summary>
    /// Derives the searchable/filterable job metadata (category, pay, skills,
    /// languages, experience flag and summary) from a raw scraped posting. The
    /// extractor is stateless and registered as a singleton.
    /// </summary>
    public sealed class JobMetadataExtractor
    {
        private const string CodingCategory = "Coding & Development";
        private const string ArabicCategory = "Arabic Writing & Localization";
        private const string MathCategory = "Math & Logic Reasoning";
        private const string AudioCategory = "Audio & Speech Evaluation";
        private const string RlhfCategory = "RLHF & Model Alignment";
        private const string GeneralCategory = "General Insights";

        private static readonly Regex ArabicRegex = new(
            @"[\u0600-\u06FF]",
            RegexOptions.Compiled);

        private static readonly Regex LatinRegex = new(
            @"[A-Za-z]",
            RegexOptions.Compiled);

        private static readonly Regex SentenceSplitRegex = new(
            @"(?<=[.!?])\s+",
            RegexOptions.Compiled);

        private static readonly Regex WhitespaceRegex = new(
            @"\s+",
            RegexOptions.Compiled);

        private static readonly Regex HorizontalWhitespaceRegex = new(
            @"[ \t\f\v\u00A0]+",
            RegexOptions.Compiled);

        private static readonly Regex ScriptStyleRegex = new(
            @"<\s*(script|style)\b[^>]*>.*?<\s*/\s*\1\s*>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

        private static readonly Regex LineBreakTagRegex = new(
            @"<\s*br\s*/?\s*>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex ListItemTagRegex = new(
            @"<\s*li\b[^>]*>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex ListItemCloseTagRegex = new(
            @"<\s*/\s*li\s*>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex BlockTagRegex = new(
            @"<\s*/?\s*(?:p|div|section|article|header|footer|main|aside|h[1-6]|ul|ol|table|thead|tbody|tr|blockquote|pre)\b[^>]*>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex RemainingHtmlTagRegex = new(
            @"<[^>]+>",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex EmptyBulletRegex = new(
            @"(?m)^\s*•\s*$",
            RegexOptions.Compiled);

        private static readonly Regex SquashedSectionHeaderRegex = new(
            @"(?<=[^\n])[ \t]*(?=(?:ABOUT THE ROLE|ABOUT THE JOB|ABOUT YOU|ABOUT US|THE ROLE|ROLE OVERVIEW|POSITION OVERVIEW|WHAT YOU WILL DO|WHAT YOU'LL DO|WHAT YOU WILL NEED|WHAT YOU'LL NEED|WHY APPLY|WHY JOIN US|KEY RESPONSIBILITIES|RESPONSIBILITIES|REQUIREMENTS|QUALIFICATIONS|PREFERRED QUALIFICATIONS|NICE TO HAVE|COMPENSATION|BENEFITS|WHAT WE OFFER|HOW TO APPLY|WHO YOU ARE|JOB DESCRIPTION|YOUR ROLE)\b)",
            RegexOptions.Compiled);

        private static readonly Regex HourlyHintRegex = new(
            @"(?:/|per\s*|an?\s*)(?:hour|hr)\b|hourly|per\s*hour|ساعة|ساعه",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex CompensationHintRegex = new(
            @"\b(?:salary|compensation|pay(?:\s*range)?|pay\s*rate|hourly\s*rate|rate\s*of\s*pay|wage|stipend|remuneration|earnings?)\b|[$€£]\s*\d[\d,.]*\s*(?:/|per\s*)(?:hour|hr|year|yr|month|week|day)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly (string Category, (string Keyword, int Weight)[] Keywords)[] CategoryRules =
        {
            (CodingCategory, new[]
            {
                ("python", 5), ("javascript", 5), ("typescript", 5), ("java ", 4), ("c++", 5),
                ("c#", 5), ("sql", 4), ("react", 4), ("node.js", 4), ("nodejs", 4),
                ("software", 4), ("developer", 4), ("engineer", 3), ("programming", 4),
                ("code review", 5), ("coding", 4), ("code", 2), ("api", 3), ("backend", 3),
                ("frontend", 3), ("full stack", 4), ("full-stack", 4), ("devops", 4),
                ("git", 3), ("algorithm", 3), ("data structure", 3), (".net", 4),
                ("django", 4), ("spring boot", 4), ("kubernetes", 3), ("docker", 3)
            }),
            (ArabicCategory, new[]
            {
                ("arabic", 6), ("arab", 3), ("localization", 5), ("localisation", 5),
                ("translation", 5), ("translator", 5), ("transcreation", 5), ("msa", 4),
                ("gulf arabic", 5), ("egyptian arabic", 5), ("arabic writing", 6),
                ("proofreading", 3), ("copywriting", 3), ("bilingual", 3),
                ("تعريب", 6), ("ترجمة", 6), ("العربية", 5), ("لغوي", 4)
            }),
            (MathCategory, new[]
            {
                ("mathematics", 6), ("math", 5), ("physics", 6), ("chemistry", 5),
                ("biology", 5), ("stem", 4), ("calculus", 5), ("algebra", 5),
                ("geometry", 4), ("probability", 4), ("statistics", 4), ("proof", 3),
                ("quantitative", 3), ("thermodynamics", 4), ("reasoning", 2),
                ("رياضيات", 5), ("فيزياء", 5), ("منطق", 3)
            }),
            (AudioCategory, new[]
            {
                ("audio", 6), ("speech", 6), ("transcription", 6), ("transcribe", 6),
                ("voice", 5), ("pronunciation", 5), ("acoustic", 5), ("phonetic", 5),
                ("listening", 3), ("speaker", 3), ("sound", 3), ("accent", 3),
                ("صوت", 6), ("نسخ", 5), ("نطق", 4)
            }),
            (RlhfCategory, new[]
            {
                ("rlhf", 7), ("alignment", 6), ("red team", 6), ("red-team", 6),
                ("preference ranking", 6), ("human feedback", 5), ("reward model", 5),
                ("safety", 4), ("jailbreak", 5), ("hallucination", 4),
                ("model behavior", 4), ("model behaviour", 4), ("prompt evaluation", 3),
                ("model evaluation", 3), ("preference", 2)
            })
        };

        private static readonly (string Name, string Keyword)[] SkillRules =
        {
            ("Python", "python"),
            ("JavaScript", "javascript"),
            ("TypeScript", "typescript"),
            ("Java", "java "),
            ("C++", "c++"),
            ("C#", "c#"),
            ("SQL", "sql"),
            ("Git", "git"),
            ("React", "react"),
            ("Node.js", "node.js"),
            ("Node.js", "nodejs"),
            (".NET", ".net"),
            ("Django", "django"),
            ("REST APIs", "rest api"),
            ("Data Annotation", "data annotation"),
            ("Data Labeling", "data labeling"),
            ("Data Labelling", "data labelling"),
            ("RLHF", "rlhf"),
            ("Prompt Engineering", "prompt engineering"),
            ("Prompt Writing", "prompt writing"),
            ("Translation", "translation"),
            ("Localization", "localization"),
            ("Transcription", "transcription"),
            ("Audio Annotation", "audio annotation"),
            ("Mathematics", "mathematics"),
            ("Mathematics", "math"),
            ("LaTeX", "latex"),
            ("Physics", "physics"),
            ("Chemistry", "chemistry"),
            ("Biology", "biology"),
            ("Statistics", "statistics"),
            ("Excel", "excel"),
            ("Technical Writing", "technical writing"),
            ("Quality Assurance", "quality assurance"),
            ("Red Teaming", "red team"),
            ("Model Evaluation", "model evaluation"),
            ("Arabic", "arabic"),
            ("English", "english")
        };

        private static readonly (string Language, string Keyword)[] LanguageRules =
        {
            ("Arabic", "arabic"),
            ("Arabic", "العربية"),
            ("English", "english"),
            ("Spanish", "spanish"),
            ("French", "french"),
            ("German", "german"),
            ("Italian", "italian"),
            ("Portuguese", "portuguese"),
            ("Turkish", "turkish"),
            ("Hindi", "hindi"),
            ("Japanese", "japanese"),
            ("Korean", "korean"),
            ("Mandarin", "mandarin"),
            ("Russian", "russian"),
            ("Dutch", "dutch")
        };

        private static readonly string[] NoExperiencePhrases =
        {
            "no experience",
            "no prior experience",
            "entry level",
            "entry-level",
            "fresh graduate",
            "student",
            "beginner",
            "training provided",
            "بدون خبرة",
            "مبتدئ",
            "حديث التخرج"
        };

        private static readonly string[] ExperiencePhrases =
        {
            "senior",
            "lead ",
            "principal",
            "staff ",
            "phd",
            "doctorate",
            "years of experience",
            "years experience",
            "experienced",
            "subject matter expert",
            "domain expert",
            "professional experience",
            "خبرة",
            "خبير"
        };

        /// <summary>
        /// Builds the derived metadata for a scraped job.
        /// </summary>
        public JobMetadata Extract(ScrapedJobRaw raw)
        {
            ArgumentNullException.ThrowIfNull(raw);

            var description = CleanDescription(raw.Description);
            var title = ScraperJsonHelper.Truncate(raw.Title, 250);
            var tagText = raw.RawSkillsOrTags is null
                ? string.Empty
                : string.Join(" ", raw.RawSkillsOrTags);

            var combined = $"{title} {description} {tagText}".Trim();
            var category = InferCategory(combined);
            var pay = ExtractPay(raw, description);
            var skills = ExtractSkills(combined, raw.RawSkillsOrTags, category);
            var languages = ExtractLanguages(combined);
            var requiresExperience = InferRequiresExperience(combined);

            return new JobMetadata(
                category,
                pay.PayRange,
                pay.MaxHourlyRate,
                skills,
                languages,
                requiresExperience,
                BuildSummary(description, title));
        }

        /// <summary>
        /// Converts a scraped HTML/plain description into readable text while
        /// preserving paragraph breaks and list bullets. Markup is never
        /// returned to the caller; the web layer encodes the resulting text.
        /// </summary>
        public string CleanDescription(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var text = WebUtility.HtmlDecode(value);
            text = ScriptStyleRegex.Replace(text, " ");
            text = LineBreakTagRegex.Replace(text, "\n");
            text = ListItemTagRegex.Replace(text, "\n• ");
            text = ListItemCloseTagRegex.Replace(text, "\n");
            text = BlockTagRegex.Replace(text, "\n");
            text = RemainingHtmlTagRegex.Replace(text, " ");
            text = text.Replace("\r\n", "\n").Replace('\r', '\n');
            text = SquashedSectionHeaderRegex.Replace(text, "\n\n");

            var lines = text.Split('\n');
            var cleanedLines = new List<string>(lines.Length);

            foreach (var rawLine in lines)
            {
                var line = HorizontalWhitespaceRegex.Replace(rawLine, " ").Trim();

                if (line.Length == 0)
                {
                    cleanedLines.Add(string.Empty);
                    continue;
                }

                if (line == "•" || line == "-" || line == "*")
                {
                    continue;
                }

                if (line.StartsWith('•'))
                {
                    line = "• " + line[1..].TrimStart();
                }

                cleanedLines.Add(line);
            }

            text = string.Join("\n", cleanedLines);
            text = EmptyBulletRegex.Replace(text, string.Empty);
            text = Regex.Replace(text, @"\n{3,}", "\n\n");

            // Keep a list that was separated by blank source lines together so
            // the view renders one <ul> instead of a stack of single-item
            // lists.
            text = Regex.Replace(
                text,
                @"(?m)^(?<bullet>•[^\n]*)\n(?:[ \t]*\n)+(?=•)",
                "${bullet}\n");

            return text.Trim();
        }

        private static string InferCategory(string text)
        {
            var normalized = text.ToLowerInvariant();
            var bestCategory = GeneralCategory;
            var bestScore = 0;

            foreach (var rule in CategoryRules)
            {
                var score = rule.Keywords
                    .Where(keyword => normalized.Contains(keyword.Keyword, StringComparison.Ordinal))
                    .Sum(keyword => keyword.Weight);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestCategory = rule.Category;
                }
            }

            return bestScore >= 2 ? bestCategory : GeneralCategory;
        }

        private static (string? PayRange, decimal? MaxHourlyRate) ExtractPay(
            ScrapedJobRaw raw,
            string description)
        {
            var payRange = ScraperJsonHelper.NormalizePayRange(raw.RawPayText);

            if (string.IsNullOrWhiteSpace(payRange) &&
                !string.IsNullOrWhiteSpace(description) &&
                CompensationHintRegex.IsMatch(description))
            {
                payRange = ScraperJsonHelper.NormalizePayRange(description);
            }

            var isYearly = ScraperJsonHelper.LooksLikeYearlyPay(payRange);
            var isHourly = HourlyHintRegex.IsMatch(payRange ?? string.Empty);
            decimal? maxHourlyRate = null;

            if (!isYearly && ScraperJsonHelper.IsValidHourlyRate(raw.MaxHourlyRate))
            {
                maxHourlyRate = Math.Round(raw.MaxHourlyRate!.Value, 2);
            }

            if (!maxHourlyRate.HasValue && !isYearly && isHourly)
            {
                maxHourlyRate = ScraperJsonHelper.ParseMaxHourlyRate(payRange);
            }

            return (payRange, maxHourlyRate);
        }

        private static string? ExtractSkills(
            string text,
            IReadOnlyList<string>? rawTags,
            string category)
        {
            var skills = new List<string>();

            if (rawTags is not null)
            {
                foreach (var tag in rawTags)
                {
                    var cleaned = ScraperJsonHelper.Truncate(tag, 40);

                    if (!string.IsNullOrWhiteSpace(cleaned))
                    {
                        skills.Add(cleaned);
                    }
                }
            }

            var normalized = text.ToLowerInvariant();

            foreach (var rule in SkillRules)
            {
                if (normalized.Contains(rule.Keyword, StringComparison.Ordinal))
                {
                    skills.Add(rule.Name);
                }
            }

            if (skills.Count == 0)
            {
                skills.AddRange(category == AudioCategory
                    ? new[] { "Listening", "Attention to Detail", "Language Proficiency" }
                    : category == ArabicCategory
                        ? new[] { "Arabic", "Written Communication", "Attention to Detail" }
                        : category == MathCategory
                            ? new[] { "Mathematics", "Logical Reasoning", "Written Communication" }
                            : new[] { "Attention to Detail", "Written Communication", "Data Quality" });
            }

            var joined = string.Join(
                ", ",
                skills
                    .Where(skill => !string.IsNullOrWhiteSpace(skill))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(20));

            return ScraperJsonHelper.Truncate(joined, 500);
        }

        private static string ExtractLanguages(string text)
        {
            var languages = new List<string>();

            foreach (var rule in LanguageRules)
            {
                if (text.Contains(rule.Keyword, StringComparison.OrdinalIgnoreCase))
                {
                    languages.Add(rule.Language);
                }
            }

            if (ArabicRegex.IsMatch(text) && !languages.Contains("Arabic", StringComparer.OrdinalIgnoreCase))
            {
                languages.Insert(0, "Arabic");
            }

            if (languages.Count == 0 ||
                (LatinRegex.IsMatch(text) && !languages.Contains("English", StringComparer.OrdinalIgnoreCase)))
            {
                languages.Add("English");
            }

            var joined = string.Join(
                ", ",
                languages.Distinct(StringComparer.OrdinalIgnoreCase).Take(8));

            return ScraperJsonHelper.Truncate(joined, 250);
        }

        private static bool InferRequiresExperience(string text)
        {
            var normalized = text.ToLowerInvariant();

            if (NoExperiencePhrases.Any(phrase =>
                    normalized.Contains(phrase, StringComparison.Ordinal)))
            {
                return false;
            }

            return ExperiencePhrases.Any(phrase =>
                normalized.Contains(phrase, StringComparison.Ordinal));
        }

        private static string BuildSummary(string description, string title)
        {
            var source = string.IsNullOrWhiteSpace(description)
                ? title
                : WhitespaceRegex.Replace(description, " ").Trim();

            if (string.IsNullOrWhiteSpace(source))
            {
                return string.Empty;
            }

            var sentences = SentenceSplitRegex.Split(source)
                .Where(sentence => !string.IsNullOrWhiteSpace(sentence))
                .Take(2);

            var summary = string.Join(" ", sentences).Trim();

            if (summary.Length > 280)
            {
                summary = summary[..277].TrimEnd() + "...";
            }

            return ScraperJsonHelper.Truncate(summary, 600);
        }
    }

    /// <summary>
    /// Metadata inferred from a raw scraped job.
    /// </summary>
    public sealed record JobMetadata(
        string CategoryName,
        string? PayRange,
        decimal? MaxHourlyRate,
        string? RequiredSkills,
        string? SupportedLanguages,
        bool RequiresExperience,
        string SummaryEn);
}
