using AITrainersHub.Domain.Enums;
using AITrainersHub.Domain.Models;
using AITrainersHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlatformStatus = AITrainersHub.Domain.Enums.PlatfromStatus.PlatformStatus;

namespace AITrainersHub.Infrastructure.DbInitializer
{
    /// <summary>
    /// Seeds a realistic, idempotent demo catalogue for local inspection. All
    /// rows are matched on stable natural keys before they are inserted, so
    /// restarting the application does not create duplicates.
    /// </summary>
    public static class DemoDataSeeder
    {
        private const string DefaultAdminEmail = "twins.jack26@gmail.com";
        private const string DefaultAdminPassword = "Admin@123";
        private const string LeaderPassword = "Leader@123";

        private sealed record CategorySeed(string Name, string Description, string[] LegacyNames);

        private sealed record CountrySeed(string IsoCode, string NameEn, string NameAr);

        private sealed record PaymentMethodSeed(string Name, string[] LegacyNames);

        private sealed record CountryLinkSeed(string IsoCode, bool IsFullySupported, string? Notes);

        private sealed record PlatformSeed(
            string Name,
            string Slug,
            string DescriptionEn,
            string DescriptionAr,
            string WebsiteUrl,
            PlatformStatus Status,
            int CreatedDaysAgo,
            string[] Categories,
            CountryLinkSeed[] Countries,
            string[] PaymentMethods,
            string? JobBoardProvider = null,
            string? JobBoardIdentifier = null);

        private sealed record OnboardingTemplate(
            int StepNumber,
            string TitleEn,
            string TitleAr,
            string DescriptionEn,
            string DescriptionAr,
            string Tip);

        private sealed record VideoSeed(
            string Title,
            GuideLanguage Language,
            string Url,
            string Author,
            int PublishedDaysAgo);

        private sealed record OpportunitySeed(
            string Title,
            string LeaderEmail,
            string PlatformSlug,
            string DescriptionEn,
            string DescriptionAr,
            string WhatsAppLink,
            bool IsApproved,
            int CreatedDaysAgo);

        private sealed record ReviewSeed(
            string PlatformSlug,
            string ReviewerName,
            int Rating,
            string Comment,
            bool IsApproved,
            int CreatedDaysAgo);

        private sealed record SuggestionSeed(
            string PlatformName,
            string Url,
            string Description,
            string SubmitterName,
            string CategoryName,
            string? Email,
            int CreatedDaysAgo);

        private sealed record AdvertisementSeed(
            string Title,
            string Subtitle,
            string CtaText,
            string CtaUrl,
            string Position);

        private sealed record JobSeed(
            string PlatformSlug,
            string CategoryName,
            string TitleEn,
            string TitleAr,
            string SummaryEn,
            string SummaryAr,
            string DescriptionEn,
            string DescriptionAr,
            string Location,
            string ApplyUrl,
            string PayRange,
            decimal MaxHourlyRate,
            string RequiredSkills,
            string SupportedLanguages,
            bool RequiresExperience,
            int PostedDaysAgo);

        private static readonly CategorySeed[] CategorySeeds =
        {
            new(
                "Coding & Development",
                "Python, JavaScript, data structures, and software engineering tasks.",
                new[] { "Coding" }),
            new(
                "Arabic Writing & Localization",
                "Arabic copywriting, translation quality, and cultural nuance.",
                new[] { "Content Writing" }),
            new(
                "Math & Logic Reasoning",
                "STEM problems, mathematical proofs, and step-by-step reasoning.",
                Array.Empty<string>()),
            new(
                "Audio & Speech Evaluation",
                "Transcription, pronunciation, and speech quality review.",
                new[] { "Audion" }),
            new(
                "RLHF & Model Alignment",
                "Preference ranking, red-teaming, and safer model behaviour.",
                Array.Empty<string>()),
            new(
                "General Insights",
                "Surveys, data labeling, and general human feedback tasks.",
                Array.Empty<string>())
        };

        private static readonly CountrySeed[] CountrySeeds =
        {
            new("EG", "Egypt", "مصر"),
            new("SA", "Saudi Arabia", "المملكة العربية السعودية"),
            new("AE", "United Arab Emirates", "الإمارات العربية المتحدة"),
            new("JO", "Jordan", "الأردن"),
            new("MA", "Morocco", "المغرب"),
            new("US", "United States", "الولايات المتحدة"),
            new("GB", "United Kingdom", "المملكة المتحدة"),
            new("DE", "Germany", "ألمانيا")
        };

        // The payment-method entity currently has a single label column, so the
        // seeded labels intentionally carry both the English and Arabic names.
        private static readonly PaymentMethodSeed[] PaymentMethodSeeds =
        {
            new("PayPal — باي بال", new[] { "PayPal Transfer", "PayPal" }),
            new("Payoneer — بايونير", new[] { "Payoneer" }),
            new("Bank Transfer — تحويل بنكي", new[] { "Bank Transfer" }),
            new("AirTM — إير تي إم", new[] { "AirTM", "Airtm" }),
            new("USDT (Crypto) — عملة USDT", new[] { "USDT (Crypto)", "USDT" })
        };

        private static readonly PlatformSeed[] PlatformSeeds =
        {
            new(
                "Outlier",
                "outlier",
                "Outlier connects subject-matter experts with flexible remote projects that improve leading generative AI models. Contributors work on coding, reasoning, multilingual writing, and evaluation tasks with weekly pay and a fully remote workflow.",
                "تربط Outlier الخبراء في مختلف المجالات بمشاريع عن بُعد مرنة لتحسين نماذج الذكاء الاصطناعي التوليدي الرائدة. يعمل المساهمون على مهام البرمجة والاستدلال والكتابة متعددة اللغات والتقييم، مع دفع أسبوعي وإمكانية العمل من أي مكان.",
                "https://outlier.ai/",
                PlatformStatus.Open,
                150,
                new[]
                {
                    "Coding & Development",
                    "Math & Logic Reasoning",
                    "RLHF & Model Alignment",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "W-9 required; USD payouts via PayPal or AirTM."),
                    new CountryLinkSeed("GB", true, "Right-to-work verification may be requested."),
                    new CountryLinkSeed("DE", true, "EU tax ID required for invoices."),
                    new CountryLinkSeed("AE", true, "Supported; local bank transfer available."),
                    new CountryLinkSeed("SA", true, "English proficiency required; project availability varies."),
                    new CountryLinkSeed("EG", false, "Limited project availability; PayPal payout supported.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "AirTM — إير تي إم",
                    "Bank Transfer — تحويل بنكي",
                    "USDT (Crypto) — عملة USDT"
                }),
            new(
                "DataAnnotation",
                "dataannotation",
                "DataAnnotation is a remote AI training platform where detail-oriented freelancers rate model responses, write high-quality prompts, and solve coding or writing tasks. Work is self-paced and paid per completed project.",
                "DataAnnotation منصة تدريب ذكاء اصطناعي عن بُعد، يقيّم فيها المستقلون المهتمون بالتفاصيل استجابات النماذج ويكتبون أوامر عالية الجودة ويحلون مهام البرمجة أو الكتابة. العمل ذاتي الوتيرة ويُدفع مقابل كل مشروع مكتمل.",
                "https://www.dataannotation.tech/",
                PlatformStatus.Open,
                140,
                new[]
                {
                    "Coding & Development",
                    "Arabic Writing & Localization",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Primary hiring region with the fastest project allocation."),
                    new CountryLinkSeed("GB", true, "Supported; GBP payouts available."),
                    new CountryLinkSeed("DE", true, "Supported for EU-based contributors.")
                },
                new[]
                {
                    "PayPal — باي بال"
                }),
            new(
                "Mercor",
                "mercor",
                "Mercor matches vetted AI trainers with fast-growing AI labs. Experts contribute to coding benchmarks, STEM reasoning datasets, and domain-specific evaluations through structured, paid engagements.",
                "تصل Mercor بين مدربي الذكاء الاصطناعي المعتمدين ومختبرات الذكاء الاصطناعي سريعة النمو. يساهم الخبراء في معايير البرمجة ومجموعات بيانات الاستدلال في مجالات العلوم والتقنية والتقييمات المتخصصة من خلال مشاريع مدفوعة ومنظمة.",
                "https://www.mercor.com/",
                PlatformStatus.Open,
                120,
                new[]
                {
                    "Coding & Development",
                    "Math & Logic Reasoning",
                    "Audio & Speech Evaluation"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Core market; most STEM projects are allocated here."),
                    new CountryLinkSeed("GB", true, "Supported; remote interviews required."),
                    new CountryLinkSeed("AE", true, "Supported for Gulf-based experts."),
                    new CountryLinkSeed("SA", true, "Supported; English and Arabic projects."),
                    new CountryLinkSeed("EG", true, "Supported for selected technical roles."),
                    new CountryLinkSeed("JO", true, "Supported for selected technical roles.")
                },
                new[]
                {
                    "Bank Transfer — تحويل بنكي",
                    "USDT (Crypto) — عملة USDT",
                    "PayPal — باي بال"
                },
                JobBoardProvider: "Mercor",
                JobBoardIdentifier: "https://www.mercor.com/jobs"),
            new(
                "Alignerr",
                "alignerr",
                "Alignerr is a community of AI trainers, linguists, and domain experts who create high-quality training data for frontier models. Projects span Arabic localization, RLHF, red-teaming, and specialist evaluation.",
                "Alignerr مجتمع من مدربي الذكاء الاصطناعي واللغويين والخبراء المتخصصين الذين ينشئون بيانات تدريب عالية الجودة للنماذج المتقدمة. تشمل المشاريع التعريب العربي وRLHF والاختبار الأحمر والتقييم المتخصص.",
                "https://www.alignerr.com/",
                PlatformStatus.Soon,
                90,
                new[]
                {
                    "Arabic Writing & Localization",
                    "RLHF & Model Alignment",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Core market for English-language evaluation projects."),
                    new CountryLinkSeed("GB", true, "Supported; right-to-work verification required."),
                    new CountryLinkSeed("AE", true, "Arabic localization projects available."),
                    new CountryLinkSeed("SA", true, "Arabic localization projects available.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "AirTM — إير تي إم"
                }),
            new(
                "Mindrift",
                "mindrift",
                "Mindrift invites freelancers to shape the next generation of AI through short, flexible missions. Contributors write prompts, review multilingual content, and provide expert feedback from anywhere.",
                "تدعو Mindrift المستقلين للمساهمة في الجيل القادم من الذكاء الاصطناعي عبر مهام قصيرة ومرنة. يكتب المساهمون الأوامر ويراجعون المحتوى متعدد اللغات ويقدمون ملاحظات متخصصة من أي مكان.",
                "https://mindrift.ai/",
                PlatformStatus.Open,
                80,
                new[]
                {
                    "Arabic Writing & Localization",
                    "Math & Logic Reasoning",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("EG", true, "Arabic and English missions available."),
                    new CountryLinkSeed("SA", true, "Arabic writing and review missions."),
                    new CountryLinkSeed("AE", true, "Arabic and English missions available."),
                    new CountryLinkSeed("JO", true, "Arabic writing and review missions."),
                    new CountryLinkSeed("MA", false, "French and Arabic missions; limited availability."),
                    new CountryLinkSeed("US", true, "English-language missions available."),
                    new CountryLinkSeed("GB", true, "English-language missions available.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "Bank Transfer — تحويل بنكي"
                }),
            new(
                "Telus Digital",
                "telus-digital",
                "Telus Digital's AI Community offers remote data annotation, transcription, and evaluation projects for global technology partners. Contributors receive structured guidelines, quality support, and flexible schedules.",
                "يوفر مجتمع الذكاء الاصطناعي في Telus Digital مشاريع عن بُعد لتعليقات البيانات والنسخ والتقييم لشركاء تقنيين حول العالم. يحصل المساهمون على إرشادات منظمة ودعم للجودة وجداول مرنة.",
                "https://www.telusdigital.com/",
                PlatformStatus.Closed,
                60,
                new[]
                {
                    "Audio & Speech Evaluation",
                    "General Insights",
                    "RLHF & Model Alignment"
                },
                new[]
                {
                    new CountryLinkSeed("EG", true, "Arabic transcription and annotation projects."),
                    new CountryLinkSeed("SA", true, "Arabic projects; local bank transfer supported."),
                    new CountryLinkSeed("AE", true, "Arabic and English projects."),
                    new CountryLinkSeed("JO", true, "Arabic projects; remote onboarding."),
                    new CountryLinkSeed("MA", false, "French and Arabic projects; limited capacity."),
                    new CountryLinkSeed("US", true, "English transcription and evaluation projects."),
                    new CountryLinkSeed("GB", true, "English projects; right-to-work checks."),
                    new CountryLinkSeed("DE", false, "German-language projects only.")
                },
                new[]
                {
                    "Bank Transfer — تحويل بنكي",
                    "PayPal — باي بال"
                }),
            new(
                "micro1",
                "micro1",
                "micro1 builds vetted engineering and domain-expert teams for AI labs, helping create high-quality training data, evaluations, and benchmark datasets. Contributors work remotely on coding, reasoning, labeling, and model-quality projects with structured feedback.",
                "تبني micro1 فرقًا معتمدة من المهندسين وخبراء المجالات لمختبرات الذكاء الاصطناعي، للمساعدة في إنشاء بيانات تدريب وتقييمات ومجموعات اختبار عالية الجودة. يعمل المساهمون عن بُعد على مشاريع البرمجة والاستدلال ووسم البيانات وجودة النماذج مع ملاحظات منظمة.",
                "https://www.micro1.ai/",
                PlatformStatus.Open,
                100,
                new[]
                {
                    "Coding & Development",
                    "General Insights",
                    "RLHF & Model Alignment"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Core market for engineering evaluations."),
                    new CountryLinkSeed("GB", true, "Supported; right-to-work checks may apply."),
                    new CountryLinkSeed("AE", true, "Supported for Gulf-based experts."),
                    new CountryLinkSeed("SA", true, "Supported; English proficiency required."),
                    new CountryLinkSeed("EG", true, "Supported for selected technical projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "Bank Transfer — تحويل بنكي"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://www.micro1.ai/jobs"),
            new(
                "SME Careers",
                "sme-careers",
                "SME Careers connects subject-matter experts in science, engineering, medicine, law, and finance with AI labs that need specialist evaluation and high-quality domain data. Projects are remote, paid hourly, and matched to verified credentials.",
                "تربط SME Careers خبراء المجالات في العلوم والهندسة والطب والقانون والمالية بمختبرات الذكاء الاصطناعي التي تحتاج إلى تقييم متخصص وبيانات مجالية عالية الجودة. المشاريع عن بُعد وتُدفع بالساعة وتُطابق مع المؤهلات الموثقة.",
                "https://www.smecareers.com/",
                PlatformStatus.Open,
                95,
                new[]
                {
                    "Math & Logic Reasoning",
                    "Coding & Development",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Primary market for STEM and legal experts."),
                    new CountryLinkSeed("GB", true, "Supported; credential verification required."),
                    new CountryLinkSeed("DE", true, "Supported for EU-based specialists."),
                    new CountryLinkSeed("AE", true, "Supported; English projects."),
                    new CountryLinkSeed("SA", true, "Supported for selected domains."),
                    new CountryLinkSeed("EG", true, "Supported for Arabic and English projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "Bank Transfer — تحويل بنكي"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://www.smecareers.com/jobs"),
            new(
                "AfterQuery",
                "afterquery",
                "AfterQuery recruits domain experts and detail-oriented contributors for AI data annotation, prompt writing, and model evaluation. Work is fully remote, project-based, and designed for students and early-career specialists.",
                "تستقطب AfterQuery خبراء المجالات والمساهمين المهتمين بالتفاصيل لتعليقات بيانات الذكاء الاصطناعي وكتابة الأوامر وتقييم النماذج. العمل عن بُعد بالكامل وقائم على المشاريع ومناسب للطلاب والمتخصصين في بداية مسيرتهم.",
                "https://www.afterquery.com/",
                PlatformStatus.Open,
                90,
                new[]
                {
                    "General Insights",
                    "Coding & Development",
                    "Math & Logic Reasoning"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Primary hiring region for annotation projects."),
                    new CountryLinkSeed("GB", true, "Supported; GBP payouts available."),
                    new CountryLinkSeed("AE", true, "Supported for Arabic and English projects."),
                    new CountryLinkSeed("SA", true, "Supported for Arabic and English projects."),
                    new CountryLinkSeed("EG", true, "Supported; flexible project hours."),
                    new CountryLinkSeed("JO", true, "Supported; flexible project hours.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "AirTM — إير تي إم"
                },
                JobBoardProvider: "Ashby",
                JobBoardIdentifier: "AfterQuery"),
            new(
                "Turing",
                "turing",
                "Turing helps AI companies build and evaluate frontier models with vetted software engineers, data scientists, and domain experts. Contributors work on coding benchmarks, code review, reasoning datasets, and model-quality evaluations.",
                "تساعد Turing شركات الذكاء الاصطناعي على بناء وتقييم النماذج المتقدمة عبر مهندسي برمجيات وعلماء بيانات وخبراء مجالات معتمدين. يعمل المساهمون على معايير البرمجة ومراجعة الأكواد ومجموعات بيانات الاستدلال وتقييمات جودة النماذج.",
                "https://www.turing.com/",
                PlatformStatus.Open,
                85,
                new[]
                {
                    "Coding & Development",
                    "Math & Logic Reasoning",
                    "RLHF & Model Alignment"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Largest project pool for senior engineers."),
                    new CountryLinkSeed("GB", true, "Supported; remote interviews required."),
                    new CountryLinkSeed("DE", true, "Supported for EU-based engineers."),
                    new CountryLinkSeed("AE", true, "Supported for Gulf-based specialists."),
                    new CountryLinkSeed("SA", true, "Supported; English projects."),
                    new CountryLinkSeed("EG", true, "Supported for selected engineering roles."),
                    new CountryLinkSeed("JO", true, "Supported for selected engineering roles."),
                    new CountryLinkSeed("MA", false, "Limited availability; French projects only.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "Bank Transfer — تحويل بنكي",
                    "USDT (Crypto) — عملة USDT"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://www.turing.com/jobs"),
            new(
                "Braintrust",
                "braintrust",
                "Braintrust is a talent network where independent experts join AI training, data annotation, and model-evaluation projects for leading labs. Members set their own rates and work remotely on short or long-term engagements.",
                "Braintrust شبكة مواهب ينضم فيها الخبراء المستقلون إلى مشاريع تدريب الذكاء الاصطناعي وتعليقات البيانات وتقييم النماذج لمختبرات رائدة. يحدد الأعضاء أسعارهم ويعملون عن بُعد في مشاريع قصيرة أو طويلة الأجل.",
                "https://www.usebraintrust.com/",
                PlatformStatus.Open,
                75,
                new[]
                {
                    "Coding & Development",
                    "RLHF & Model Alignment",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Core market; USD payouts."),
                    new CountryLinkSeed("GB", true, "Supported; right-to-work checks."),
                    new CountryLinkSeed("DE", true, "Supported for EU-based experts."),
                    new CountryLinkSeed("AE", true, "Supported for remote engagements."),
                    new CountryLinkSeed("SA", true, "Supported; English projects."),
                    new CountryLinkSeed("EG", true, "Supported for selected projects.")
                },
                new[]
                {
                    "USDT (Crypto) — عملة USDT",
                    "Bank Transfer — تحويل بنكي",
                    "PayPal — باي بال"
                },
                JobBoardProvider: "Braintrust",
                JobBoardIdentifier: "https://app.usebraintrust.com/jobs/"),
            new(
                "Terac",
                "terac",
                "Terac runs flexible AI training missions for bilingual contributors, including prompt writing, response ranking, and Arabic localization. Missions are self-paced, quality-scored, and paid through transparent project rates.",
                "تدير Terac مهام تدريب ذكاء اصطناعي مرنة للمساهمين ثنائيي اللغة، بما في ذلك كتابة الأوامر وترتيب الاستجابات والتعريب العربي. المهام ذاتية الوتيرة وتُقيّم بالجودة وتُدفع وفق أسعار مشاريع واضحة.",
                "https://www.terac.com/",
                PlatformStatus.Open,
                70,
                new[]
                {
                    "Arabic Writing & Localization",
                    "General Insights",
                    "RLHF & Model Alignment"
                },
                new[]
                {
                    new CountryLinkSeed("EG", true, "Arabic and English missions."),
                    new CountryLinkSeed("SA", true, "Arabic prompt-writing missions."),
                    new CountryLinkSeed("AE", true, "Arabic and English missions."),
                    new CountryLinkSeed("JO", true, "Arabic writing missions."),
                    new CountryLinkSeed("MA", true, "Arabic and French missions."),
                    new CountryLinkSeed("US", true, "English-language missions."),
                    new CountryLinkSeed("GB", true, "English-language missions.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "AirTM — إير تي إم"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://www.terac.com/jobs"),
            new(
                "Rex",
                "rex",
                "Rex connects global contributors with AI training and evaluation projects in audio, speech, language, and general data annotation. The platform focuses on clear guidelines, fast quality feedback, and flexible remote schedules.",
                "تربط Rex المساهمين حول العالم بمشاريع تدريب وتقييم الذكاء الاصطناعي في الصوت والكلام واللغة وتعليقات البيانات العامة. تركز المنصة على إرشادات واضحة وملاحظات جودة سريعة وجداول مرنة عن بُعد.",
                "https://rex.ai/",
                PlatformStatus.Open,
                65,
                new[]
                {
                    "Audio & Speech Evaluation",
                    "General Insights",
                    "RLHF & Model Alignment"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "English-language audio projects."),
                    new CountryLinkSeed("GB", true, "English-language audio projects."),
                    new CountryLinkSeed("AE", true, "Arabic and English projects."),
                    new CountryLinkSeed("SA", true, "Arabic and English projects."),
                    new CountryLinkSeed("EG", true, "Arabic audio and annotation projects."),
                    new CountryLinkSeed("JO", true, "Arabic audio and annotation projects."),
                    new CountryLinkSeed("MA", true, "Arabic and French projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "AirTM — إير تي إم",
                    "USDT (Crypto) — عملة USDT"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://rex.ai/jobs"),
            new(
                "Sovrano AI",
                "sovrano-ai",
                "Sovrano AI partners with AI teams that need multilingual data, localization review, and speech evaluation. The platform recruits Arabic, English, and European language specialists for remote, project-based work.",
                "تتعاون Sovrano AI مع فرق الذكاء الاصطناعي التي تحتاج إلى بيانات متعددة اللغات ومراجعة التعريب وتقييم الكلام. تستقطب المنصة متخصصي العربية والإنجليزية واللغات الأوروبية للعمل عن بُعد وفق المشاريع.",
                "https://www.sovrano.ai/",
                PlatformStatus.Soon,
                60,
                new[]
                {
                    "Arabic Writing & Localization",
                    "Audio & Speech Evaluation",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("EG", true, "Arabic localization projects."),
                    new CountryLinkSeed("SA", true, "Arabic localization projects."),
                    new CountryLinkSeed("AE", true, "Arabic and English projects."),
                    new CountryLinkSeed("JO", true, "Arabic localization projects."),
                    new CountryLinkSeed("MA", true, "Arabic and French projects."),
                    new CountryLinkSeed("US", true, "English-language projects."),
                    new CountryLinkSeed("GB", true, "English-language projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "Bank Transfer — تحويل بنكي"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://www.sovrano.ai/jobs"),
            new(
                "Babel Audio",
                "babel-audio",
                "Babel Audio collects and evaluates multilingual speech data for conversational AI. Contributors record short prompts, transcribe conversations, and rate pronunciation and audio quality from a quiet workspace.",
                "تجمع Babel Audio وتقيّم بيانات كلام متعددة اللغات للذكاء الاصطناعي الحواري. يسجل المساهمون أوامر قصيرة وينسخون المحادثات ويقيّمون النطق وجودة الصوت من مساحة عمل هادئة.",
                "https://babel.audio/",
                PlatformStatus.Open,
                55,
                new[]
                {
                    "Audio & Speech Evaluation",
                    "Arabic Writing & Localization",
                    "General Insights"
                },
                new[]
                {
                    new CountryLinkSeed("EG", true, "Egyptian Arabic speech projects."),
                    new CountryLinkSeed("SA", true, "Gulf Arabic speech projects."),
                    new CountryLinkSeed("AE", true, "Arabic and English speech projects."),
                    new CountryLinkSeed("JO", true, "Arabic speech projects."),
                    new CountryLinkSeed("MA", true, "Arabic and French speech projects."),
                    new CountryLinkSeed("US", true, "English speech projects."),
                    new CountryLinkSeed("GB", true, "English speech projects."),
                    new CountryLinkSeed("DE", true, "German speech projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "AirTM — إير تي إم",
                    "Bank Transfer — تحويل بنكي"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://babel.audio/jobs"),
            new(
                "Vetto",
                "vetto",
                "Vetto is a remote data-annotation and AI evaluation platform for detail-oriented contributors. Projects cover text labeling, search relevance, content moderation, and quality assurance with clear rubrics and weekly payouts.",
                "Vetto منصة عن بُعد لتعليقات البيانات وتقييم الذكاء الاصطناعي للمساهمين المهتمين بالتفاصيل. تشمل المشاريع وسم النصوص وملاءمة البحث ومراجعة المحتوى وضمان الجودة مع معايير واضحة ودفعات أسبوعية.",
                "https://www.vetto.ai/",
                PlatformStatus.Open,
                50,
                new[]
                {
                    "General Insights",
                    "Coding & Development",
                    "RLHF & Model Alignment"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Primary market for annotation projects."),
                    new CountryLinkSeed("GB", true, "Supported; GBP payouts available."),
                    new CountryLinkSeed("DE", true, "Supported for EU-based contributors."),
                    new CountryLinkSeed("AE", true, "Supported for Arabic and English projects."),
                    new CountryLinkSeed("SA", true, "Supported for Arabic projects."),
                    new CountryLinkSeed("EG", true, "Supported for Arabic and English projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير"
                },
                JobBoardProvider: "Greenhouse",
                JobBoardIdentifier: "vetto"),
            new(
                "Atlas Capture",
                "atlas-capture",
                "Atlas Capture builds high-quality image, video, and audio datasets for AI companies. Annotators work through browser-based tools that support computer-vision labeling, quality review, and multilingual data collection.",
                "تبني Atlas Capture مجموعات بيانات عالية الجودة من الصور والفيديو والصوت لشركات الذكاء الاصطناعي. يعمل الموسمون عبر أدوات تعمل بالمتصفح تدعم وسم الرؤية الحاسوبية ومراجعة الجودة وجمع البيانات متعددة اللغات.",
                "https://www.atlascapture.io/",
                PlatformStatus.Soon,
                45,
                new[]
                {
                    "General Insights",
                    "Audio & Speech Evaluation",
                    "Arabic Writing & Localization"
                },
                new[]
                {
                    new CountryLinkSeed("EG", true, "Arabic annotation and data collection."),
                    new CountryLinkSeed("SA", true, "Arabic annotation projects."),
                    new CountryLinkSeed("AE", true, "Arabic and English projects."),
                    new CountryLinkSeed("JO", true, "Arabic annotation projects."),
                    new CountryLinkSeed("MA", true, "Arabic and French projects."),
                    new CountryLinkSeed("US", true, "English annotation projects."),
                    new CountryLinkSeed("GB", true, "English annotation projects."),
                    new CountryLinkSeed("DE", true, "German annotation projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Payoneer — بايونير",
                    "AirTM — إير تي إم"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://www.atlascapture.io/jobs"),
            new(
                "Ethos",
                "ethos",
                "Ethos brings together AI safety researchers, red-teamers, and domain experts to stress-test frontier models. Engagements focus on adversarial evaluation, policy review, and high-quality written reasoning.",
                "تجمع Ethos باحثي أمان الذكاء الاصطناعي وفريق الاختبار الأحمر وخبراء المجالات لاختبار النماذج المتقدمة. تركز المشاريع على التقييم العدائي ومراجعة السياسات والاستدلال الكتابي عالي الجودة.",
                "https://www.ethos.ai/",
                PlatformStatus.Open,
                40,
                new[]
                {
                    "RLHF & Model Alignment",
                    "General Insights",
                    "Coding & Development"
                },
                new[]
                {
                    new CountryLinkSeed("US", true, "Core market for safety and policy experts."),
                    new CountryLinkSeed("GB", true, "Supported; right-to-work checks."),
                    new CountryLinkSeed("DE", true, "Supported for EU-based researchers."),
                    new CountryLinkSeed("AE", true, "Supported for remote engagements."),
                    new CountryLinkSeed("SA", true, "Supported; English projects."),
                    new CountryLinkSeed("EG", true, "Supported for selected projects.")
                },
                new[]
                {
                    "PayPal — باي بال",
                    "Bank Transfer — تحويل بنكي",
                    "USDT (Crypto) — عملة USDT"
                },
                JobBoardProvider: "UniversalWeb",
                JobBoardIdentifier: "https://www.ethos.ai/jobs")
        };

        private static readonly JobSeed[] JobSeeds =
        {
            new(
                "outlier",
                "RLHF & Model Alignment",
                "Arabic RLHF Evaluator (Remote)",
                "مقيّم RLHF للغة العربية (عن بُعد)",
                "Review Arabic prompts and rank model responses for helpfulness, accuracy, and cultural nuance while following a detailed evaluation rubric.",
                "راجع الأوامر العربية وقيّم استجابات النماذج من حيث الفائدة والدقة والملاءمة الثقافية مع اتباع معايير تقييم مفصلة.",
                "Evaluate Arabic-language prompts and model answers for a frontier AI assistant. You will rank responses, explain your reasoning in English, flag hallucinations or unsafe content, and apply the project rubric consistently. The work is fully remote with flexible hours, weekly payouts, and a short calibration task before your first paid batch.",
                "قيّم الأوامر العربية وإجابات النماذج لمساعد ذكاء اصطناعي متقدم. سترتب الاستجابات وتشرح أسبابك بالإنجليزية وتحدد الإجابات المختلقة أو غير الآمنة وتطبق معايير المشروع باستمرار. العمل عن بُعد بالكامل بساعات مرنة ودفعات أسبوعية ومهمة معايرة قصيرة قبل أول دفعة مدفوعة.",
                "Remote — MENA",
                "https://outlier.ai/apply",
                "$18 - $32 / hour",
                32m,
                "Modern Standard Arabic, RLHF, Prompt Evaluation, Written Communication, Cultural Nuance",
                "Arabic, English",
                false,
                2),
            new(
                "outlier",
                "Coding & Development",
                "Python Coding Data Specialist",
                "أخصائي بيانات برمجة Python",
                "Solve Python tasks, review generated code, and write reference solutions and tests for an AI coding dataset.",
                "حل مهام Python وراجع الأكواد المولدة واكتب حلولًا مرجعية واختبارات لمجموعة بيانات تدريب الذكاء الاصطناعي.",
                "Create high-quality Python training examples for a coding assistant. Tasks include fixing edge cases, explaining algorithms, writing unit tests, and comparing generated solutions against a reference implementation. You should be comfortable with Git, code review, and explaining technical decisions clearly in English.",
                "أنشئ أمثلة تدريب عالية الجودة بلغة Python لمساعد برمجي. تشمل المهام إصلاح الحالات الاستثنائية وشرح الخوارزميات وكتابة اختبارات الوحدة ومقارنة الحلول المولدة بتنفيذ مرجعي. يجب أن تكون متمكنًا من Git ومراجعة الأكواد وشرح القرارات التقنية بوضوح بالإنجليزية.",
                "Remote — Worldwide",
                "https://outlier.ai/apply",
                "$25 - $45 / hour",
                45m,
                "Python, Git, Unit Testing, Code Review, Data Structures",
                "English",
                true,
                5),
            new(
                "mercor",
                "Math & Logic Reasoning",
                "Mathematics Reasoning Expert",
                "خبير استدلال رياضي",
                "Build step-by-step solutions for calculus, probability, and discrete mathematics tasks used to evaluate frontier models.",
                "أنشئ حلولًا خطوة بخطوة لمسائل التفاضل والتكامل والاحتمالات والرياضيات المتقطعة المستخدمة في تقييم النماذج المتقدمة.",
                "Produce rigorous, readable solutions for a mathematics benchmark. You will verify model outputs, identify incorrect intermediate steps, and write alternative explanations for the same problem. Strong LaTeX skills and a degree in mathematics, physics, or a related STEM field are preferred.",
                "أنتج حلولًا دقيقة وسهلة القراءة لمعيار تقييم رياضي. ستتحقق من مخرجات النماذج وتحدد الخطوات الوسيطة الخاطئة وتكتب تفسيرات بديلة للمسألة نفسها. يُفضل إتقان LaTeX والحصول على شهادة في الرياضيات أو الفيزياء أو مجال علمي مرتبط.",
                "Remote — Worldwide",
                "https://www.mercor.com/apply",
                "$40 - $70 / hour",
                70m,
                "Mathematics, Calculus, Probability, LaTeX, Step-by-Step Reasoning",
                "English",
                true,
                3),
            new(
                "micro1",
                "Coding & Development",
                "AI Coding Evaluator (TypeScript)",
                "مقيّم برمجة ذكاء اصطناعي (TypeScript)",
                "Evaluate TypeScript and Node.js code generated by AI models, reproduce bugs, and document the correct implementation.",
                "قيّم أكواد TypeScript وNode.js المولدة بواسطة نماذج الذكاء الاصطناعي وأعد إنتاج الأخطاء ووثّق التنفيذ الصحيح.",
                "Join an evaluation pod that reviews AI-generated TypeScript for correctness, security, and maintainability. You will run the code, reproduce failures, write concise findings, and suggest a fixed implementation. Experience with React, Node.js, testing frameworks, and code review is required.",
                "انضم إلى فريق تقييم يراجع أكواد TypeScript المولدة بالذكاء الاصطناعي من حيث الصحة والأمان وقابلية الصيانة. ستشغل الكود وتعيد إنتاج الأخطاء وتكتب ملاحظات موجزة وتقترح تنفيذًا مصححًا. يلزم خبرة في React وNode.js وأطر الاختبار ومراجعة الأكواد.",
                "Remote — Worldwide",
                "https://www.micro1.ai/apply",
                "$30 - $55 / hour",
                55m,
                "TypeScript, Node.js, React, Unit Testing, Code Review",
                "English",
                true,
                6),
            new(
                "sme-careers",
                "Math & Logic Reasoning",
                "Physics Domain Expert — AI Benchmarking",
                "خبير فيزياء — معايير تقييم الذكاء الاصطناعي",
                "Author and review graduate-level physics problems that test reasoning, calculation, and explanation quality in AI models.",
                "ألّف وراجع مسائل فيزياء بمستوى الدراسات العليا لاختبار الاستدلال والحساب وجودة الشرح في نماذج الذكاء الاصطناعي.",
                "Design physics benchmark items covering mechanics, electromagnetism, thermodynamics, and modern physics. Each item needs a clean statement, a verified solution, common-error analysis, and a grading rubric. A PhD or master's degree in physics and prior teaching experience are strongly preferred.",
                "صمم عناصر معيار فيزياء تغطي الميكانيكا والكهرومغناطيسية والديناميكا الحرارية والفيزياء الحديثة. يحتاج كل عنصر إلى صياغة واضحة وحل موثق وتحليل للأخطاء الشائعة ومعيار تصحيح. يُفضل بشدة الحصول على دكتوراه أو ماجستير في الفيزياء وخبرة تدريسية.",
                "Remote — US/EU",
                "https://www.smecareers.com/apply",
                "$50 - $90 / hour",
                90m,
                "Physics, Problem Solving, Technical Writing, Data Analysis",
                "English",
                true,
                7),
            new(
                "afterquery",
                "General Insights",
                "Data Annotation Specialist (Entry Level)",
                "أخصائي تعليقات بيانات (مبتدئ)",
                "Label text, classify search results, and review short AI responses using clear guidelines. No prior experience required.",
                "وسم النصوص وصنّف نتائج البحث وراجع استجابات ذكاء اصطناعي قصيرة باستخدام إرشادات واضحة. لا تُشترط خبرة سابقة.",
                "Annotate text and search-relevance data for an AI assistant. You will follow a detailed guideline, label examples accurately, and flag ambiguous cases for review. Training is provided, hours are flexible, and strong attention to detail matters more than previous experience.",
                "وسم بيانات النصوص وملاءمة البحث لمساعد ذكاء اصطناعي. ستتبع دليلًا مفصلًا وتوسم الأمثلة بدقة وتحدد الحالات الغامضة للمراجعة. يُقدم التدريب والساعات مرنة والاهتمام بالتفاصيل أهم من الخبرة السابقة.",
                "Remote — Worldwide",
                "https://www.afterquery.com/apply",
                "$18 - $28 / hour",
                28m,
                "Data Annotation, Attention to Detail, Excel, Written Communication",
                "English",
                false,
                1),
            new(
                "turing",
                "Coding & Development",
                "LLM Code Reviewer",
                "مراجع أكواد لنماذج LLM",
                "Review Python and Java code generated by large language models, find defects, and write concise, actionable fixes.",
                "راجع أكواد Python وJava المولدة بواسطة النماذج اللغوية الكبيرة واكتشف العيوب واكتب إصلاحات موجزة قابلة للتنفيذ.",
                "Evaluate code produced by frontier LLMs for correctness, efficiency, and style. You will run test suites, identify security issues, compare alternative fixes, and write a short review that another engineer can apply immediately. Strong Python or Java skills and clear technical writing are required.",
                "قيّم الأكواد التي تنتجها النماذج اللغوية المتقدمة من حيث الصحة والكفاءة والأسلوب. ستشغل مجموعات الاختبار وتحدد مشكلات الأمان وتقارن الإصلاحات البديلة وتكتب مراجعة قصيرة يمكن لمهندس آخر تطبيقها فورًا. يلزم إتقان Python أو Java وكتابة تقنية واضحة.",
                "Remote — Worldwide",
                "https://www.turing.com/apply",
                "$35 - $60 / hour",
                60m,
                "Python, Java, Code Review, Technical Writing, Algorithms",
                "English",
                true,
                4),
            new(
                "braintrust",
                "RLHF & Model Alignment",
                "RLHF Alignment Reviewer",
                "مراجع محاذاة RLHF",
                "Rank model responses, red-team edge cases, and document safety concerns for an alignment-focused AI project.",
                "رتّب استجابات النماذج واختبر الحالات الحدية ووثّق مخاوف الأمان لمشروع ذكاء اصطناعي يركز على المحاذاة.",
                "Compare pairs of model responses for helpfulness, harmlessness, and honesty. You will apply a preference rubric, write a short rationale, and escalate unsafe or policy-violating outputs. Experience with RLHF, red teaming, or AI safety evaluation is required.",
                "قارن أزواجًا من استجابات النماذج من حيث الفائدة وعدم الضرر والصدق. ستطبق معيار تفضيل وتكتب تبريرًا قصيرًا وتصعّد المخرجات غير الآمنة أو المخالفة للسياسات. يلزم خبرة في RLHF أو الاختبار الأحمر أو تقييم أمان الذكاء الاصطناعي.",
                "Remote — Worldwide",
                "https://app.usebraintrust.com/jobs/",
                "$30 - $50 / hour",
                50m,
                "RLHF, Preference Ranking, Red Teaming, Model Evaluation, Technical Writing",
                "English",
                true,
                8),
            new(
                "terac",
                "Arabic Writing & Localization",
                "Arabic Prompt Writer (No Experience Required)",
                "كاتب أوامر عربية (بدون خبرة)",
                "Write natural Arabic prompts and reference answers for a conversational AI project. Training and examples are provided.",
                "اكتب أوامر عربية طبيعية وإجابات مرجعية لمشروع ذكاء اصطناعي حواري. يُقدم التدريب والأمثلة.",
                "Create everyday and professional Arabic prompts that reflect how real users speak. For each prompt, write a helpful reference answer and note any cultural or dialect considerations. Native or near-native Arabic, good research habits, and basic English are required; no previous AI experience is needed.",
                "أنشئ أوامر عربية يومية ومهنية تعكس طريقة تحدث المستخدمين الحقيقيين. اكتب لكل أمر إجابة مرجعية مفيدة ولاحظ أي اعتبارات ثقافية أو لهجية. يلزم إتقان العربية كلغة أم أو بمستوى قريب منها وعادات بحث جيدة وإنجليزية أساسية، ولا تُشترط خبرة سابقة في الذكاء الاصطناعي.",
                "Remote — MENA",
                "https://www.terac.com/apply",
                "$15 - $25 / hour",
                25m,
                "Arabic, Prompt Writing, Research, Attention to Detail",
                "Arabic, English",
                false,
                2),
            new(
                "rex",
                "Audio & Speech Evaluation",
                "Audio Transcription Reviewer — Arabic",
                "مراجع نسخ صوتي — العربية",
                "Check Arabic transcripts against short audio clips and correct spelling, speaker turns, and missed words.",
                "تحقق من النسخ العربية مقابل مقاطع صوتية قصيرة وصحح الإملاء وأدوار المتحدثين والكلمات المفقودة.",
                "Review machine-generated transcripts for Egyptian and Gulf Arabic audio. You will listen to short clips, fix omissions and spelling errors, mark unclear speech, and follow a consistent annotation guideline. Headphones, a quiet workspace, and reliable internet are required; no prior experience is necessary.",
                "راجع النسخ المولدة آليًا لمقاطع صوتية بالعربية المصرية والخليجية. ستستمع إلى مقاطع قصيرة وتصحح الإغفالات والأخطاء الإملائية وتحدد الكلام غير الواضح وتتبع دليل وسم متسق. يلزم استخدام سماعات ومساحة هادئة وإنترنت مستقر، ولا تُشترط خبرة سابقة.",
                "Remote — Worldwide",
                "https://rex.ai/apply",
                "$12 - $20 / hour",
                20m,
                "Arabic Transcription, Listening, Attention to Detail, Audio Annotation",
                "Arabic, English",
                false,
                3),
            new(
                "sovrano-ai",
                "Arabic Writing & Localization",
                "Arabic <> English Localization Specialist",
                "أخصائي تعريب عربي <> إنجليزي",
                "Localize product interfaces and AI-generated copy from English to Arabic while preserving tone, terminology, and cultural fit.",
                "عرّب واجهات المنتجات والنصوص المولدة بالذكاء الاصطناعي من الإنجليزية إلى العربية مع الحفاظ على النبرة والمصطلحات والملاءمة الثقافية.",
                "Translate and review product strings, help-center articles, and AI-generated marketing copy. You will maintain a glossary, flag source-text issues, and deliver polished Arabic that reads naturally for Gulf and Egyptian audiences. Professional English, native Arabic, and experience with CAT tools or localization platforms are required.",
                "ترجم وراجع نصوص المنتجات ومقالات مركز المساعدة والنصوص التسويقية المولدة بالذكاء الاصطناعي. ستحافظ على مسرد المصطلحات وتحدد مشكلات النص المصدر وتقدم عربية مصقولة تُقرأ بشكل طبيعي للجمهور الخليجي والمصري. يلزم إتقان الإنجليزية بمستوى مهني والعربية كلغة أم وخبرة في أدوات الترجمة بمساعدة الحاسوب أو منصات التعريب.",
                "Remote — MENA",
                "https://www.sovrano.ai/apply",
                "$22 - $38 / hour",
                38m,
                "Translation, Localization, CAT Tools, Proofreading, Arabic, English",
                "Arabic, English",
                true,
                9),
            new(
                "babel-audio",
                "Audio & Speech Evaluation",
                "Speech Data Annotator (Egyptian Arabic)",
                "موسم بيانات كلام (العربية المصرية)",
                "Record short Egyptian Arabic prompts and label pronunciation, clarity, and background noise for a speech dataset.",
                "سجّل أوامر قصيرة بالعربية المصرية ووسم النطق والوضوح والضوضاء الخلفية لمجموعة بيانات كلام.",
                "Contribute natural Egyptian Arabic speech samples and annotation for a conversational AI dataset. Tasks include recording short prompts, marking pronunciation issues, classifying background noise, and reviewing clips for quality. A quiet room, a decent microphone or headset, and stable internet are required; training is provided.",
                "ساهم بعينات كلام ووسم بالعربية المصرية الطبيعية لمجموعة بيانات ذكاء اصطناعي حواري. تشمل المهام تسجيل أوامر قصيرة وتحديد مشكلات النطق وتصنيف الضوضاء الخلفية ومراجعة المقاطع للجودة. يلزم غرفة هادئة وميكروفون أو سماعة جيدة وإنترنت مستقر، ويُقدم التدريب.",
                "Remote — MENA",
                "https://babel.audio/apply",
                "$16 - $28 / hour",
                28m,
                "Egyptian Arabic, Phonetics, Audio Annotation, Listening, Quality Assurance",
                "Arabic, English",
                false,
                5),
            new(
                "vetto",
                "General Insights",
                "Junior AI Data Annotator",
                "موسم بيانات ذكاء اصطناعي مبتدئ",
                "Label short text and image tasks, follow clear quality rubrics, and help improve an AI assistant. No experience required.",
                "وسم مهام نصية وصورية قصيرة واتبع معايير جودة واضحة وساعد في تحسين مساعد ذكاء اصطناعي. لا تُشترط خبرة.",
                "Join a beginner-friendly annotation team working on text classification, search relevance, and content quality. You will complete a short paid assessment, follow detailed examples, and receive feedback to improve your accuracy. Flexible hours and weekly payouts are available.",
                "انضم إلى فريق وسم مناسب للمبتدئين يعمل على تصنيف النصوص وملاءمة البحث وجودة المحتوى. ستكمل تقييمًا قصيرًا مدفوعًا وتتبع أمثلة مفصلة وتحصل على ملاحظات لتحسين دقتك. تتوفر ساعات مرنة ودفعات أسبوعية.",
                "Remote — Worldwide",
                "https://www.vetto.ai/apply",
                "$10 - $16 / hour",
                16m,
                "Data Labeling, Attention to Detail, English, Quality Assurance",
                "English",
                false,
                1),
            new(
                "atlas-capture",
                "General Insights",
                "Computer Vision Annotation Specialist",
                "أخصائي وسم رؤية حاسوبية",
                "Draw bounding boxes, classify objects, and review image annotations for a computer-vision training dataset.",
                "ارسم صناديق الإحاطة وصنّف الكائنات وراجع تعليقات الصور لمجموعة بيانات تدريب رؤية حاسوبية.",
                "Annotate images and short video frames using a browser-based labeling tool. You will draw accurate bounding boxes, assign object classes, and review your work against a quality checklist. A mouse or stylus, a reliable computer, and strong attention to detail are required; no prior experience is necessary.",
                "وسم الصور وإطارات الفيديو القصيرة باستخدام أداة وسم تعمل بالمتصفح. سترسم صناديق إحاطة دقيقة وتعيّن فئات الكائنات وتراجع عملك وفق قائمة تحقق للجودة. يلزم استخدام فأرة أو قلم رقمي وحاسوب موثوق واهتمام قوي بالتفاصيل، ولا تُشترط خبرة سابقة.",
                "Remote — Worldwide",
                "https://www.atlascapture.io/apply",
                "$14 - $22 / hour",
                22m,
                "Image Annotation, Bounding Boxes, Quality Assurance, Attention to Detail",
                "English",
                false,
                6),
            new(
                "ethos",
                "RLHF & Model Alignment",
                "AI Safety Red Teamer (Domain Expert)",
                "مختبر أمان ذكاء اصطناعي (خبير مجالي)",
                "Design adversarial prompts, probe model weaknesses, and write policy-grounded findings for a frontier AI safety program.",
                "صمم أوامر عدائية واختبر نقاط ضعف النماذج واكتب نتائج مستندة إلى السياسات لبرنامج أمان ذكاء اصطناعي متقدم.",
                "Stress-test a frontier model across your domain of expertise. You will design adversarial scenarios, document model behavior, assess policy risk, and recommend concrete mitigations. Experience in AI safety, security research, red teaming, or a regulated domain such as law, medicine, or finance is required.",
                "اختبر نموذجًا متقدمًا في مجال خبرتك. ستصمم سيناريوهات عدائية وتوثق سلوك النموذج وتقيّم مخاطر السياسات وتوصي بتخفيفات ملموسة. يلزم خبرة في أمان الذكاء الاصطناعي أو أبحاث الأمن أو الاختبار الأحمر أو مجال منظم مثل القانون أو الطب أو المالية.",
                "Remote — Worldwide",
                "https://www.ethos.ai/apply",
                "$45 - $80 / hour",
                80m,
                "Red Teaming, AI Safety, Policy Review, Technical Writing, Risk Analysis",
                "English",
                true,
                10)
        };

        private static readonly OnboardingTemplate[] OnboardingTemplates =
        {
            new(
                1,
                "Create your {platform} account",
                "أنشئ حسابك على {platform}",
                "Register with a professional email address and choose the country where you are legally eligible to work. Use your real name so it matches your identity documents.",
                "سجّل باستخدام بريد إلكتروني احترافي واختر الدولة التي يحق لك العمل منها قانونيًا. استخدم اسمك الحقيقي ليتطابق مع مستندات الهوية.",
                "Use a professional email and the name shown on your ID. / استخدم بريدًا احترافيًا والاسم الظاهر في هويتك."),
            new(
                2,
                "Complete your expert profile",
                "أكمل ملف الخبير",
                "Add your areas of expertise, languages, education, and weekly availability. A complete profile helps the platform match you with the most relevant projects.",
                "أضف مجالات خبرتك واللغات ومؤهلاتك وعدد الساعات الأسبوعية المتاحة. الملف المكتمل يساعد المنصة على مطابقتك مع المشاريع الأنسب.",
                "Be specific about your skills and available hours. / كن محددًا في مهاراتك وساعاتك المتاحة."),
            new(
                3,
                "Verify your identity and payout details",
                "وثّق هويتك وبيانات الدفع",
                "Complete the secure identity and payment verification flow. Keep your legal name, address, and tax information consistent across all documents.",
                "أكمل مسار التحقق الآمن من الهوية والدفع. حافظ على تطابق اسمك القانوني وعنوانك وبياناتك الضريبية في جميع المستندات.",
                "Prepare a clear ID photo and a valid payment account. / جهّز صورة هوية واضحة وحساب دفع صالحًا."),
            new(
                4,
                "Pass the skills assessment",
                "اجتز اختبار المهارات",
                "Read every instruction before answering. Show your reasoning step by step, follow the style guide, and never include personal or copyrighted information.",
                "اقرأ كل التعليمات قبل الإجابة. أظهر خطوات تفكيرك بوضوح واتبع دليل الأسلوب ولا تضمّن معلومات شخصية أو محمية بحقوق النشر.",
                "Quality beats speed in the assessment. / الجودة أهم من السرعة في الاختبار."),
            new(
                5,
                "Start your first project",
                "ابدأ مشروعك الأول",
                "Accept a small project, review the task guidelines, and submit a careful sample. Track reviewer feedback and keep response times within the platform's expected window.",
                "اقبل مشروعًا صغيرًا وراجع إرشادات المهمة وقدّم نموذجًا دقيقًا. تابع ملاحظات المراجعين وحافظ على أوقات استجابة ضمن المدة المتوقعة في المنصة.",
                "Ask for clarification early instead of guessing. / اطلب التوضيح مبكرًا بدلًا من التخمين.")
        };

        private static readonly Dictionary<string, VideoSeed[]> VideoSeeds = new(StringComparer.OrdinalIgnoreCase)
        {
            ["outlier"] = new[]
            {
                new VideoSeed(
                    "Outlier AI onboarding: application, assessment, and first project",
                    GuideLanguage.English,
                    "https://www.youtube.com/results?search_query=outlier+ai+onboarding+guide",
                    "AI Trainers Hub",
                    40),
                new VideoSeed(
                    "دليل Outlier للمدربين العرب: من التسجيل إلى أول مهمة",
                    GuideLanguage.Arabic,
                    "https://www.youtube.com/results?search_query=outlier+ai+arabic+tutorial",
                    "AI Trainers Hub Arabic",
                    32)
            },
            ["dataannotation"] = new[]
            {
                new VideoSeed(
                    "How to pass the DataAnnotation starter assessment",
                    GuideLanguage.English,
                    "https://www.youtube.com/results?search_query=dataannotation+starter+assessment",
                    "AI Trainers Hub",
                    36),
                new VideoSeed(
                    "شرح DataAnnotation بالعربية: التسجيل والتقييم",
                    GuideLanguage.Arabic,
                    "https://www.youtube.com/results?search_query=dataannotation+arabic+tutorial",
                    "AI Trainers Hub Arabic",
                    28)
            },
            ["mercor"] = new[]
            {
                new VideoSeed(
                    "Mercor profile, interview, and project matching walkthrough",
                    GuideLanguage.English,
                    "https://www.youtube.com/results?search_query=mercor+ai+trainer+interview",
                    "AI Trainers Hub",
                    34),
                new VideoSeed(
                    "كيف تجهز ملفك على Mercor وتجتاز المقابلة",
                    GuideLanguage.Arabic,
                    "https://www.youtube.com/results?search_query=mercor+arabic+guide",
                    "AI Trainers Hub Arabic",
                    24)
            },
            ["alignerr"] = new[]
            {
                new VideoSeed(
                    "Alignerr AI trainer application and onboarding guide",
                    GuideLanguage.English,
                    "https://www.youtube.com/results?search_query=alignerr+ai+trainer+guide",
                    "AI Trainers Hub",
                    30),
                new VideoSeed(
                    "دليل Alignerr بالعربية: التسجيل ومشاريع التعريب",
                    GuideLanguage.Arabic,
                    "https://www.youtube.com/results?search_query=alignerr+arabic+localization",
                    "AI Trainers Hub Arabic",
                    22)
            },
            ["mindrift"] = new[]
            {
                new VideoSeed(
                    "Mindrift onboarding: your first AI mission",
                    GuideLanguage.English,
                    "https://www.youtube.com/results?search_query=mindrift+onboarding+guide",
                    "AI Trainers Hub",
                    26),
                new VideoSeed(
                    "ابدأ مع Mindrift: دليل المهام الأولى",
                    GuideLanguage.Arabic,
                    "https://www.youtube.com/results?search_query=mindrift+arabic+tutorial",
                    "AI Trainers Hub Arabic",
                    18)
            },
            ["telus-digital"] = new[]
            {
                new VideoSeed(
                    "Telus Digital AI Community application tips",
                    GuideLanguage.English,
                    "https://www.youtube.com/results?search_query=telus+digital+ai+community+application",
                    "AI Trainers Hub",
                    24),
                new VideoSeed(
                    "التسجيل في مجتمع Telus Digital للذكاء الاصطناعي",
                    GuideLanguage.Arabic,
                    "https://www.youtube.com/results?search_query=telus+digital+arabic+community",
                    "AI Trainers Hub Arabic",
                    16)
            }
        };

        private static readonly OpportunitySeed[] OpportunitySeeds =
        {
            new(
                "Arabic RLHF Evaluator",
                "sara.hassan@example.com",
                "outlier",
                "Review Arabic prompts and rank model responses for helpfulness, accuracy, and cultural nuance. You will follow a detailed rubric, document your reasoning in English, and flag unsafe or hallucinated answers. Strong Modern Standard Arabic, 10–15 flexible hours per week, and reliable internet are required.",
                "راجع الأوامر العربية وقيّم استجابات النماذج من حيث الفائدة والدقة والملاءمة الثقافية. ستتبع معايير مفصلة وتوثق أسباب التقييم بالإنجليزية وتحدد الإجابات غير الآمنة أو المختلقة. يتطلب إتقان العربية الفصحى والتفرغ من 10 إلى 15 ساعة أسبوعيًا واتصالًا مستقرًا بالإنترنت.",
                "https://wa.me/201001234501?text=Arabic%20RLHF%20Evaluator",
                true,
                18),
            new(
                "Python Coding Trainer",
                "omar.khalid@example.com",
                "dataannotation",
                "Solve Python coding tasks and write clear reference solutions for an AI training dataset. You will explain edge cases, review generated code, and suggest tests. Solid Python fundamentals, Git experience, and at least 8 hours per week are required.",
                "حل مهام برمجة بلغة Python وكتابة حلول مرجعية واضحة لمجموعة بيانات تدريب الذكاء الاصطناعي. ستشرح الحالات الاستثنائية وتراجع الأكواد المولدة وتقترح اختبارات. يتطلب أساسيات قوية في Python وخبرة في Git والتفرغ 8 ساعات أسبوعيًا على الأقل.",
                "https://wa.me/201001234502?text=Python%20Coding%20Trainer",
                true,
                15),
            new(
                "STEM Reasoning Specialist",
                "sara.hassan@example.com",
                "mercor",
                "Create step-by-step solutions for math, physics, and logic problems used to evaluate frontier models. Strong written reasoning and the ability to catch subtle calculation errors are essential. A STEM degree or teaching experience is preferred.",
                "أنشئ حلولًا خطوة بخطوة لمسائل الرياضيات والفيزياء والمنطق المستخدمة في تقييم النماذج المتقدمة. يلزم استدلال كتابي قوي والقدرة على اكتشاف أخطاء الحساب الدقيقة، ويُفضل وجود شهادة في العلوم أو خبرة تدريسية.",
                "https://wa.me/201001234503?text=STEM%20Reasoning%20Specialist",
                true,
                12),
            new(
                "Arabic Localization Reviewer",
                "omar.khalid@example.com",
                "alignerr",
                "Review Arabic localizations of product interfaces and AI-generated copy. Check grammar, terminology, tone, and cultural fit, then leave actionable feedback for the localization team. Native Arabic fluency and professional English are required.",
                "راجع التعريب العربي لواجهات المنتجات والنصوص المولدة بالذكاء الاصطناعي. تحقق من القواعد والمصطلحات والنبرة والملاءمة الثقافية، وقدم ملاحظات قابلة للتنفيذ لفريق التعريب. يلزم إتقان العربية كلغة أم والإنجليزية بمستوى مهني.",
                "https://wa.me/201001234504?text=Arabic%20Localization%20Reviewer",
                true,
                10),
            new(
                "Speech Data Annotator (Arabic)",
                "sara.hassan@example.com",
                "telus-digital",
                "Transcribe and label short Arabic audio clips, including Egyptian and Gulf dialects. Mark speaker turns, background noise, and pronunciation issues using a structured annotation tool. Headphones and a quiet workspace are required.",
                "انسخ ووسم مقاطع صوتية عربية قصيرة، بما في ذلك اللهجات المصرية والخليجية. حدد أدوار المتحدثين والضوضاء الخلفية ومشكلات النطق باستخدام أداة وسم منظمة. يلزم استخدام سماعات ومساحة عمل هادئة.",
                "https://wa.me/201001234505?text=Speech%20Data%20Annotator",
                true,
                8),
            new(
                "AI Content Editor",
                "omar.khalid@example.com",
                "mindrift",
                "Edit AI-generated articles for clarity, factual consistency, and tone. You will rewrite weak sections, verify claims against provided sources, and apply the editorial style guide. Excellent written English and a sharp editorial eye are essential.",
                "حرر مقالات مولدة بالذكاء الاصطناعي من حيث الوضوح والاتساق الواقعي والنبرة. ستُعيد صياغة الأجزاء الضعيفة وتتحقق من الادعاءات مقابل المصادر المقدمة وتطبق دليل الأسلوب التحريري. يلزم إتقان الكتابة الإنجليزية وعين تحريرية دقيقة.",
                "https://wa.me/201001234506?text=AI%20Content%20Editor",
                true,
                6),
            new(
                "Mathematics Assessment Contributor",
                "sara.hassan@example.com",
                "mercor",
                "Design short mathematics assessments and grading rubrics for an AI evaluation suite. Topics include algebra, probability, and discrete math. A teaching background and experience writing assessment items are preferred.",
                "صمم اختبارات رياضيات قصيرة ومعايير تصحيح لمجموعة تقييم ذكاء اصطناعي. تشمل الموضوعات الجبر والاحتمالات والرياضيات المتقطعة، ويُفضل وجود خلفية تدريسية وخبرة في كتابة أسئلة التقييم.",
                "https://wa.me/201001234507?text=Mathematics%20Assessment",
                false,
                4),
            new(
                "Gulf Arabic Prompt Writer",
                "omar.khalid@example.com",
                "outlier",
                "Write natural Gulf Arabic prompts and reference answers for a conversational AI project. The role requires idiomatic fluency, attention to dialect differences, and 6–10 hours per week. Prior prompt-writing experience is a plus.",
                "اكتب أوامر عربية خليجية طبيعية وإجابات مرجعية لمشروع ذكاء اصطناعي حواري. يتطلب الدور طلاقة اصطلاحية واهتمامًا بفروق اللهجات والتفرغ من 6 إلى 10 ساعات أسبوعيًا، وتُعد خبرة كتابة الأوامر ميزة إضافية.",
                "https://wa.me/201001234508?text=Gulf%20Arabic%20Prompt%20Writer",
                false,
                2)
        };

        private static readonly ReviewSeed[] ReviewSeeds =
        {
            new(
                "outlier",
                "Sara Ahmed",
                5,
                "The onboarding was clear and payment arrived on time. Coding tasks are challenging but fair, and the reviewers explain what needs improvement.",
                true,
                45),
            new(
                "outlier",
                "Omar Khaled",
                4,
                "Good variety of reasoning projects and responsive support. Project availability changes from week to week, so flexibility helps.",
                true,
                38),
            new(
                "dataannotation",
                "Laila Mansour",
                5,
                "The assessment took time, but the instructions were precise and payment was reliable. I especially liked the writing and logic tasks.",
                true,
                35),
            new(
                "dataannotation",
                "Youssef Adel",
                4,
                "Steady work when projects are available. I would like to see more Arabic-language tasks and clearer expectations for retries.",
                true,
                28),
            new(
                "mercor",
                "Nour El-Sayed",
                5,
                "The interview process was professional and the rate matched the role. My first STEM project started within a week.",
                false,
                20),
            new(
                "mercor",
                "Karim Mostafa",
                4,
                "Great platform for STEM specialists. Communication could be faster during onboarding, but the project quality is excellent.",
                true,
                18),
            new(
                "alignerr",
                "Huda Al-Zahrani",
                5,
                "Excellent Arabic localization projects with helpful reviewer feedback. The guidelines are detailed and the work is interesting.",
                true,
                16),
            new(
                "alignerr",
                "Rania Benali",
                3,
                "Interesting tasks, but project availability fluctuates. The quality team is responsive when a task needs clarification.",
                true,
                14),
            new(
                "mindrift",
                "Ahmed Al-Masri",
                4,
                "Short missions fit around my studies and the platform is easy to use. Payments have been consistent so far.",
                true,
                12),
            new(
                "mindrift",
                "Mariam Hassan",
                5,
                "Clear guidelines and a friendly community. My first payout was smooth, and the Arabic writing missions are genuinely varied.",
                true,
                10),
            new(
                "telus-digital",
                "Daniel Weber",
                4,
                "Transcription work is well organized, though the application took a few weeks. The feedback loop is useful for improving accuracy.",
                false,
                8),
            new(
                "telus-digital",
                "Fatima Zahra",
                3,
                "Good experience overall, but some tasks were repetitive. The flexible schedule is a real advantage for students.",
                false,
                5)
        };

        private static readonly SuggestionSeed[] SuggestionSeeds =
        {
            new(
                "Prolific",
                "https://www.prolific.com/",
                "A research platform with frequent AI feedback and survey studies. It would be useful to add payout details, country availability, and typical study lengths to the directory.",
                "Hassan Ali",
                "General Insights",
                null,
                9),
            new(
                "Remotasks",
                "https://www.remotasks.com/",
                "منصة كبيرة لتعليقات البيانات ومهام الرؤية الحاسوبية والبرمجة. تختلف جودة التأهيل حسب المشروع، لذلك أرى أهمية إضافة تجارب المساهمين ومعلومات الدفع.",
                "Dina Farouk",
                "Coding & Development",
                null,
                6),
            new(
                "OneForma",
                "https://www.oneforma.com/",
                "Offers transcription, localization, and AI evaluation projects in Arabic. A good fit for bilingual contributors, with project-based onboarding and flexible hours.",
                "Yasmin Haddad",
                "Arabic Writing & Localization",
                null,
                3)
        };

        private static readonly AdvertisementSeed[] AdvertisementSeeds =
        {
            new(
                "Become a Certified AI Trainer",
                "Join a free 7-day bootcamp and learn how to pass platform assessments with confidence.",
                "Reserve your seat",
                "https://example.com/ai-trainer-bootcamp",
                "Hero"),
            new(
                "Get Paid to Review AI Responses",
                "Flexible remote work for bilingual experts across coding, writing, and reasoning projects.",
                "Explore roles",
                "https://example.com/remote-ai-roles",
                "Sidebar"),
            new(
                "Arabic AI Talent Program",
                "Premium opportunities for Arabic-speaking evaluators, localizers, and prompt writers.",
                "Apply now",
                "https://example.com/arabic-ai-talent",
                "BetweenCards")
        };

        public static async Task SeedAsync(
            AppDbContext dbContext,
            UserManager<ApplicationUser> userManager)
        {
            await PurgeCorruptedScrapedJobsAsync(dbContext);
            await EnsureDefaultAdminAsync(userManager);
            var leaders = await EnsureLeaderAsync(
                userManager,
                "Sara Hassan",
                "sara.hassan@example.com");
            var leaderTwo = await EnsureLeaderAsync(
                userManager,
                "Omar Khalid",
                "omar.khalid@example.com");

            var leadersByEmail = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase)
            {
                [leaders.Email!] = leaders,
                [leaderTwo.Email!] = leaderTwo
            };

            var categories = await EnsureCategoriesAsync(dbContext);
            var countries = await EnsureCountriesAsync(dbContext);
            var paymentMethods = await EnsurePaymentMethodsAsync(dbContext);

            var platformResult = await EnsurePlatformsAsync(dbContext);
            await ClearLegacyPlatformContentAsync(dbContext, platformResult.LegacyPlatformIds);
            await EnsurePlatformLinksAsync(
                dbContext,
                platformResult.Platforms,
                categories,
                countries,
                paymentMethods);
            await EnsureOnboardingStepsAsync(dbContext, platformResult.Platforms);
            await EnsureVideoGuidesAsync(dbContext, platformResult.Platforms);
            await EnsureWorkOpportunitiesAsync(
                dbContext,
                platformResult.Platforms,
                leadersByEmail);
            await EnsureReviewsAsync(dbContext, platformResult.Platforms);
            await EnsureSuggestionsAsync(dbContext, categories);
            await EnsureAdvertisementsAsync(dbContext);
            await EnsureJobsAsync(dbContext, platformResult.Platforms, categories);

            await dbContext.SaveChangesAsync();
        }

        private static async Task EnsureDefaultAdminAsync(UserManager<ApplicationUser> userManager)
        {
            var admin = await userManager.FindByEmailAsync(DefaultAdminEmail);

            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    DisplayName = "Dev Mina",
                    UserName = DefaultAdminEmail,
                    Email = DefaultAdminEmail,
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-180)
                };

                var createResult = await userManager.CreateAsync(admin, DefaultAdminPassword);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Could not create the default admin: " +
                        string.Join(" ", createResult.Errors.Select(error => error.Description)));
                }
            }
            else if (!admin.IsActive)
            {
                admin.IsActive = true;
                await userManager.UpdateAsync(admin);
            }

            if (!await userManager.IsInRoleAsync(admin, Helpers.AdminRole))
            {
                await userManager.AddToRoleAsync(admin, Helpers.AdminRole);
            }
        }

        private static async Task<ApplicationUser> EnsureLeaderAsync(
            UserManager<ApplicationUser> userManager,
            string displayName,
            string email)
        {
            var leader = await userManager.FindByEmailAsync(email);

            if (leader is null)
            {
                leader = new ApplicationUser
                {
                    DisplayName = displayName,
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-90)
                };

                var createResult = await userManager.CreateAsync(leader, LeaderPassword);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create the demo leader {email}: " +
                        string.Join(" ", createResult.Errors.Select(error => error.Description)));
                }
            }
            else
            {
                leader.DisplayName = displayName;
                leader.EmailConfirmed = true;
                leader.IsActive = true;
                await userManager.UpdateAsync(leader);
            }

            if (!await userManager.IsInRoleAsync(leader, Helpers.LeaderRole))
            {
                await userManager.AddToRoleAsync(leader, Helpers.LeaderRole);
            }

            return leader;
        }

        private static async Task<Dictionary<string, Category>> EnsureCategoriesAsync(AppDbContext dbContext)
        {
            var categories = await dbContext.Categories.ToListAsync();

            foreach (var seed in CategorySeeds)
            {
                var category = categories.FirstOrDefault(item =>
                    string.Equals(item.Name, seed.Name, StringComparison.OrdinalIgnoreCase));

                if (category is null)
                {
                    category = categories.FirstOrDefault(item =>
                        seed.LegacyNames.Any(legacy =>
                            string.Equals(item.Name, legacy, StringComparison.OrdinalIgnoreCase)));

                    if (category is null)
                    {
                        category = new Category(seed.Name, seed.Description);
                        dbContext.Categories.Add(category);
                        categories.Add(category);
                    }
                    else
                    {
                        category.Name = seed.Name;
                        category.Description = seed.Description;
                    }
                }
                else
                {
                    category.Description = seed.Description;
                }
            }

            await dbContext.SaveChangesAsync();

            return categories
                .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        }

        private static async Task<Dictionary<string, Country>> EnsureCountriesAsync(AppDbContext dbContext)
        {
            var countries = await dbContext.Countries.ToListAsync();

            foreach (var seed in CountrySeeds)
            {
                var country = countries.FirstOrDefault(item =>
                    string.Equals(item.IsoCode, seed.IsoCode, StringComparison.OrdinalIgnoreCase));

                if (country is null)
                {
                    country = new Country(seed.NameAr, seed.NameEn, seed.IsoCode);
                    dbContext.Countries.Add(country);
                    countries.Add(country);
                }
                else
                {
                    country.NameEn = seed.NameEn;
                    country.NameAr = seed.NameAr;
                }
            }

            await dbContext.SaveChangesAsync();

            return countries
                .GroupBy(item => item.IsoCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        }

        private static async Task<Dictionary<string, PaymentMethod>> EnsurePaymentMethodsAsync(AppDbContext dbContext)
        {
            var methods = await dbContext.PaymentMethods.ToListAsync();

            foreach (var seed in PaymentMethodSeeds)
            {
                var method = methods.FirstOrDefault(item =>
                    string.Equals(item.Name, seed.Name, StringComparison.OrdinalIgnoreCase));

                if (method is null)
                {
                    method = methods.FirstOrDefault(item =>
                        seed.LegacyNames.Any(legacy =>
                            string.Equals(item.Name, legacy, StringComparison.OrdinalIgnoreCase)));

                    if (method is null)
                    {
                        method = new PaymentMethod(seed.Name);
                        dbContext.PaymentMethods.Add(method);
                        methods.Add(method);
                    }
                    else
                    {
                        method.Name = seed.Name;
                    }
                }
            }

            await dbContext.SaveChangesAsync();

            return methods
                .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        }

        private sealed record PlatformSeedResult(
            Dictionary<string, Platform> Platforms,
            List<Guid> LegacyPlatformIds);

        private static async Task<PlatformSeedResult> EnsurePlatformsAsync(AppDbContext dbContext)
        {
            var platforms = await dbContext.Platforms.ToListAsync();
            var legacyPlatformIds = new List<Guid>();

            foreach (var seed in PlatformSeeds)
            {
                var platform = platforms.FirstOrDefault(item =>
                    string.Equals(item.Slug, seed.Slug, StringComparison.OrdinalIgnoreCase));

                platform ??= platforms.FirstOrDefault(item =>
                    string.Equals(item.Name, seed.Name, StringComparison.OrdinalIgnoreCase));

                if (platform is null && string.Equals(seed.Slug, "outlier", StringComparison.OrdinalIgnoreCase))
                {
                    platform = platforms.FirstOrDefault(item =>
                        string.Equals(item.Slug, "test-platform", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(item.Name, "Test Platform", StringComparison.OrdinalIgnoreCase));
                }

                if (platform is null)
                {
                    platform = new Platform(
                        seed.Name,
                        seed.Slug,
                        seed.DescriptionAr,
                        seed.DescriptionEn,
                        seed.WebsiteUrl,
                        null,
                        seed.Status,
                        seed.JobBoardProvider,
                        seed.JobBoardIdentifier)
                    {
                        CreatedAt = DateTime.UtcNow.AddDays(-seed.CreatedDaysAgo)
                    };

                    dbContext.Platforms.Add(platform);
                    platforms.Add(platform);
                }
                else
                {
                    if (string.Equals(platform.Slug, "test-platform", StringComparison.OrdinalIgnoreCase))
                    {
                        legacyPlatformIds.Add(platform.Id);
                    }

                    platform.Name = seed.Name;
                    platform.Slug = seed.Slug;
                    platform.DescriptionAr = seed.DescriptionAr;
                    platform.DescriptionEn = seed.DescriptionEn;
                    platform.WebsiteUrl = seed.WebsiteUrl;
                    platform.Status = seed.Status;

                    // Only adopt the seeded provider configuration when present so
                    // a manually configured board is never wiped by a null seed.
                    if (!string.IsNullOrWhiteSpace(seed.JobBoardProvider))
                    {
                        platform.JobBoardProvider = seed.JobBoardProvider;
                    }

                    if (!string.IsNullOrWhiteSpace(seed.JobBoardIdentifier))
                    {
                        platform.JobBoardIdentifier = seed.JobBoardIdentifier;
                    }
                }
            }

            await dbContext.SaveChangesAsync();

            var seededPlatforms = platforms
                .Where(item => PlatformSeeds.Any(seed =>
                    string.Equals(seed.Slug, item.Slug, StringComparison.OrdinalIgnoreCase)))
                .GroupBy(item => item.Slug, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

            return new PlatformSeedResult(seededPlatforms, legacyPlatformIds);
        }

        private static async Task EnsureJobsAsync(
            AppDbContext dbContext,
            Dictionary<string, Platform> platforms,
            Dictionary<string, Category> categories)
        {
            // Seed only manual demo jobs. Rows synchronized from an external
            // provider always have an ExternalJobId and must never be matched
            // against (or overwritten by) the demo catalogue.
            var existingJobs = await dbContext.Jobs
                .Where(job => job.ExternalJobId == null)
                .ToListAsync();

            foreach (var seed in JobSeeds)
            {
                if (!platforms.TryGetValue(seed.PlatformSlug, out var platform) ||
                    !categories.TryGetValue(seed.CategoryName, out var category))
                {
                    continue;
                }

                var existingJob = existingJobs.FirstOrDefault(job =>
                    job.PlatformId == platform.Id &&
                    string.Equals(job.TitleEn, seed.TitleEn, StringComparison.OrdinalIgnoreCase));

                if (existingJob is not null)
                {
                    // UI copy is English-only. Clear the old Arabic title and
                    // summary on rows created by earlier seed runs.
                    existingJob.TitleAr = null;
                    existingJob.SummaryAr = null;
                    continue;
                }

                var job = new Job(
                    platform.Id,
                    category.Id,
                    seed.TitleEn,
                    seed.DescriptionEn,
                    seed.Location,
                    seed.ApplyUrl,
                    titleAr: null,
                    summaryEn: seed.SummaryEn,
                    summaryAr: null,
                    descriptionAr: seed.DescriptionAr,
                    payRange: seed.PayRange,
                    maxHourlyRate: seed.MaxHourlyRate,
                    requiredSkills: seed.RequiredSkills,
                    supportedLanguages: seed.SupportedLanguages,
                    requiresExperience: seed.RequiresExperience,
                    postedAt: DateTime.UtcNow.AddDays(-seed.PostedDaysAgo));

                dbContext.Jobs.Add(job);
                existingJobs.Add(job);
            }
        }

        /// <summary>
        /// Deletes scraped rows that were produced from non-job payload values
        /// (for example Mercor UI filter numbers such as "150", "149", "148").
        /// Manually managed jobs never have a SourceProvider and are untouched.
        /// </summary>
        private static async Task PurgeCorruptedScrapedJobsAsync(AppDbContext dbContext)
        {
            var scrapedJobs = await dbContext.Jobs
                .Where(job => job.SourceProvider != null && job.SourceProvider != string.Empty)
                .Select(job => new
                {
                    job.Id,
                    job.TitleEn,
                    job.DescriptionEn
                })
                .ToListAsync();

            var corruptedIds = scrapedJobs
                .Where(job => IsCorruptedScrapedJob(job.TitleEn, job.DescriptionEn))
                .Select(job => job.Id)
                .ToList();

            if (corruptedIds.Count == 0)
            {
                return;
            }

            await dbContext.Jobs
                .Where(job => corruptedIds.Contains(job.Id))
                .ExecuteDeleteAsync();
        }

        private static bool IsCorruptedScrapedJob(string? title, string? description)
        {
            var normalizedTitle = title?.Trim() ?? string.Empty;

            if (normalizedTitle.Length < 5 || !normalizedTitle.Any(char.IsLetter))
            {
                return true;
            }

            var normalizedDescription = description?.Trim() ?? string.Empty;

            return normalizedDescription.Length < 15
                || !normalizedDescription.Any(char.IsLetter);
        }

        private static async Task ClearLegacyPlatformContentAsync(
            AppDbContext dbContext,
            List<Guid> legacyPlatformIds)
        {
            if (legacyPlatformIds.Count == 0)
            {
                return;
            }

            foreach (var platformId in legacyPlatformIds)
            {
                await dbContext.OnboardingSteps
                    .Where(item => item.PlatformId == platformId)
                    .ExecuteDeleteAsync();
                await dbContext.VideoGuides
                    .Where(item => item.PlatformId == platformId)
                    .ExecuteDeleteAsync();
                await dbContext.Reviews
                    .Where(item => item.PlatformId == platformId)
                    .ExecuteDeleteAsync();
                await dbContext.WorkOpportunities
                    .Where(item => item.PlatformId == platformId)
                    .ExecuteDeleteAsync();
                await dbContext.PlatformCategories
                    .Where(item => item.PlatformId == platformId)
                    .ExecuteDeleteAsync();
                await dbContext.PlatformCountries
                    .Where(item => item.PlatformId == platformId)
                    .ExecuteDeleteAsync();
                await dbContext.PlatformPaymentMethods
                    .Where(item => item.PlatformId == platformId)
                    .ExecuteDeleteAsync();
            }
        }

        private static async Task EnsurePlatformLinksAsync(
            AppDbContext dbContext,
            Dictionary<string, Platform> platforms,
            Dictionary<string, Category> categories,
            Dictionary<string, Country> countries,
            Dictionary<string, PaymentMethod> paymentMethods)
        {
            foreach (var seed in PlatformSeeds)
            {
                if (!platforms.TryGetValue(seed.Slug, out var platform))
                {
                    continue;
                }

                var desiredCategoryIds = seed.Categories
                    .Select(name => categories[name].Id)
                    .ToHashSet();

                var categoryLinks = await dbContext.PlatformCategories
                    .Where(item => item.PlatformId == platform.Id)
                    .ToListAsync();

                foreach (var categoryId in desiredCategoryIds)
                {
                    if (categoryLinks.All(item => item.CategoryId != categoryId))
                    {
                        dbContext.PlatformCategories.Add(new PlatformCategory(platform.Id, categoryId));
                    }
                }

                dbContext.PlatformCategories.RemoveRange(
                    categoryLinks.Where(item => !desiredCategoryIds.Contains(item.CategoryId)));

                var countryLinks = await dbContext.PlatformCountries
                    .Where(item => item.PlatformId == platform.Id)
                    .ToListAsync();

                foreach (var countrySeed in seed.Countries)
                {
                    var country = countries[countrySeed.IsoCode];
                    var link = countryLinks.FirstOrDefault(item => item.CountryId == country.Id);

                    if (link is null)
                    {
                        dbContext.PlatformCountries.Add(new PlatformCountry(
                            platform.Id,
                            country.Id,
                            countrySeed.IsFullySupported,
                            countrySeed.Notes));
                    }
                    else
                    {
                        link.IsFullySupported = countrySeed.IsFullySupported;
                        link.Notes = countrySeed.Notes;
                    }
                }

                var desiredCountryIds = seed.Countries
                    .Select(item => countries[item.IsoCode].Id)
                    .ToHashSet();

                dbContext.PlatformCountries.RemoveRange(
                    countryLinks.Where(item => !desiredCountryIds.Contains(item.CountryId)));

                var paymentLinks = await dbContext.PlatformPaymentMethods
                    .Where(item => item.PlatformId == platform.Id)
                    .ToListAsync();

                var desiredPaymentIds = seed.PaymentMethods
                    .Select(name => paymentMethods[name].Id)
                    .ToHashSet();

                foreach (var paymentId in desiredPaymentIds)
                {
                    if (paymentLinks.All(item => item.PaymentMethodId != paymentId))
                    {
                        dbContext.PlatformPaymentMethods.Add(new PlatformPaymentMethod(platform.Id, paymentId));
                    }
                }

                dbContext.PlatformPaymentMethods.RemoveRange(
                    paymentLinks.Where(item => !desiredPaymentIds.Contains(item.PaymentMethodId)));
            }
        }

        private static async Task EnsureOnboardingStepsAsync(
            AppDbContext dbContext,
            Dictionary<string, Platform> platforms)
        {
            var steps = await dbContext.OnboardingSteps.ToListAsync();

            foreach (var seed in PlatformSeeds)
            {
                if (!platforms.TryGetValue(seed.Slug, out var platform))
                {
                    continue;
                }

                var platformSteps = steps
                    .Where(item => item.PlatformId == platform.Id)
                    .ToList();

                foreach (var template in OnboardingTemplates)
                {
                    var step = platformSteps.FirstOrDefault(item => item.StepNumber == template.StepNumber);

                    if (step is null)
                    {
                        step = new OnboardingStep(
                            platform.Id,
                            template.StepNumber,
                            template.TitleAr.Replace("{platform}", platform.Name),
                            template.TitleEn.Replace("{platform}", platform.Name),
                            template.DescriptionAr,
                            template.DescriptionEn,
                            template.Tip,
                            null);

                        dbContext.OnboardingSteps.Add(step);
                        platformSteps.Add(step);
                    }
                    else
                    {
                        step.TitleAr = template.TitleAr.Replace("{platform}", platform.Name);
                        step.TitleEn = template.TitleEn.Replace("{platform}", platform.Name);
                        step.DescriptionAr = template.DescriptionAr;
                        step.DescriptionEn = template.DescriptionEn;
                        step.Tip = template.Tip;
                    }
                }

                dbContext.OnboardingSteps.RemoveRange(
                    platformSteps.Where(item => item.StepNumber < 1 || item.StepNumber > OnboardingTemplates.Length));
            }
        }

        private static async Task EnsureVideoGuidesAsync(
            AppDbContext dbContext,
            Dictionary<string, Platform> platforms)
        {
            var guides = await dbContext.VideoGuides.ToListAsync();

            foreach (var platformSeed in PlatformSeeds)
            {
                if (!platforms.TryGetValue(platformSeed.Slug, out var platform) ||
                    !VideoSeeds.TryGetValue(platformSeed.Slug, out var videoSeeds))
                {
                    continue;
                }

                foreach (var videoSeed in videoSeeds)
                {
                    var guide = guides.FirstOrDefault(item =>
                        item.PlatformId == platform.Id &&
                        string.Equals(item.Url, videoSeed.Url, StringComparison.OrdinalIgnoreCase));

                    if (guide is null)
                    {
                        guide = new VideoGuide(
                            platform.Id,
                            videoSeed.Title,
                            videoSeed.Language,
                            videoSeed.Url,
                            "YouTube",
                            videoSeed.Author,
                            DateTime.UtcNow.AddDays(-videoSeed.PublishedDaysAgo))
                        {
                            IsApproved = true,
                            CreatedAt = DateTime.UtcNow.AddDays(-videoSeed.PublishedDaysAgo)
                        };

                        dbContext.VideoGuides.Add(guide);
                        guides.Add(guide);
                    }
                    else
                    {
                        guide.Title = videoSeed.Title;
                        guide.Language = videoSeed.Language;
                        guide.SourceType = "YouTube";
                        guide.AuthorOrChannel = videoSeed.Author;
                        guide.PublishedAt = DateTime.UtcNow.AddDays(-videoSeed.PublishedDaysAgo);
                        guide.IsApproved = true;
                    }
                }
            }
        }

        private static async Task EnsureWorkOpportunitiesAsync(
            AppDbContext dbContext,
            Dictionary<string, Platform> platforms,
            Dictionary<string, ApplicationUser> leaders)
        {
            var opportunities = await dbContext.WorkOpportunities.ToListAsync();

            foreach (var seed in OpportunitySeeds)
            {
                if (!platforms.TryGetValue(seed.PlatformSlug, out var platform) ||
                    !leaders.TryGetValue(seed.LeaderEmail, out var leader))
                {
                    continue;
                }

                var opportunity = opportunities.FirstOrDefault(item =>
                    item.LeaderId == leader.Id &&
                    item.PlatformId == platform.Id &&
                    string.Equals(item.Title, seed.Title, StringComparison.OrdinalIgnoreCase));

                if (opportunity is null)
                {
                    opportunity = new WorkOpportunity(
                        leader.Id,
                        platform.Id,
                        seed.Title,
                        seed.DescriptionAr,
                        seed.DescriptionEn,
                        seed.WhatsAppLink)
                    {
                        IsApproved = seed.IsApproved,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow.AddDays(-seed.CreatedDaysAgo)
                    };

                    dbContext.WorkOpportunities.Add(opportunity);
                    opportunities.Add(opportunity);
                }
                else
                {
                    opportunity.DescriptionAr = seed.DescriptionAr;
                    opportunity.DescriptionEn = seed.DescriptionEn;
                    opportunity.WhatsAppLink = seed.WhatsAppLink;
                    opportunity.IsApproved = seed.IsApproved;
                    opportunity.IsActive = true;
                }
            }
        }

        private static async Task EnsureReviewsAsync(
            AppDbContext dbContext,
            Dictionary<string, Platform> platforms)
        {
            var reviews = await dbContext.Reviews.ToListAsync();

            foreach (var seed in ReviewSeeds)
            {
                if (!platforms.TryGetValue(seed.PlatformSlug, out var platform))
                {
                    continue;
                }

                var review = reviews.FirstOrDefault(item =>
                    item.PlatformId == platform.Id &&
                    string.Equals(item.ReviewerName, seed.ReviewerName, StringComparison.OrdinalIgnoreCase));

                if (review is null)
                {
                    review = new Review(platform.Id, seed.ReviewerName, seed.Rating, seed.Comment)
                    {
                        IsApproved = seed.IsApproved,
                        CreatedAt = DateTime.UtcNow.AddDays(-seed.CreatedDaysAgo)
                    };

                    dbContext.Reviews.Add(review);
                    reviews.Add(review);
                }
                else
                {
                    review.Rating = seed.Rating;
                    review.Comment = seed.Comment;
                    review.IsApproved = seed.IsApproved;
                }
            }
        }

        private static async Task EnsureSuggestionsAsync(
            AppDbContext dbContext,
            Dictionary<string, Category> categories)
        {
            var suggestions = await dbContext.PlatformSuggestions.ToListAsync();

            foreach (var seed in SuggestionSeeds)
            {
                var suggestion = suggestions.FirstOrDefault(item =>
                    string.Equals(item.PlatformName, seed.PlatformName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(item.SubmitterName, seed.SubmitterName, StringComparison.OrdinalIgnoreCase));

                var categoryId = categories.TryGetValue(seed.CategoryName, out var category)
                    ? category.Id
                    : (Guid?)null;

                if (suggestion is null)
                {
                    suggestion = new PlatformSuggestion(
                        seed.PlatformName,
                        seed.Url,
                        seed.Description,
                        seed.SubmitterName,
                        categoryId)
                    {
                        EmailOfUser = seed.Email,
                        IsReviewed = false,
                        CreatedAt = DateTime.UtcNow.AddDays(-seed.CreatedDaysAgo)
                    };

                    dbContext.PlatformSuggestions.Add(suggestion);
                    suggestions.Add(suggestion);
                }
                else
                {
                    suggestion.Url = seed.Url;
                    suggestion.Description = seed.Description;
                    suggestion.CategoryId = categoryId;
                    suggestion.EmailOfUser = seed.Email;
                    suggestion.IsReviewed = false;
                }
            }
        }

        private static async Task EnsureAdvertisementsAsync(AppDbContext dbContext)
        {
            var advertisements = await dbContext.Advertisements.ToListAsync();
            var today = DateTime.UtcNow.Date;

            foreach (var seed in AdvertisementSeeds)
            {
                var advertisement = advertisements.FirstOrDefault(item =>
                    string.Equals(item.Position, seed.Position, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(item.Title, seed.Title, StringComparison.OrdinalIgnoreCase));

                if (advertisement is null)
                {
                    advertisement = new Advertisement(
                        seed.Title,
                        seed.Subtitle,
                        seed.CtaText,
                        seed.CtaUrl,
                        seed.Position,
                        true,
                        today.AddDays(-7),
                        today.AddDays(60))
                    {
                        CreatedAt = DateTime.UtcNow.AddDays(-7)
                    };

                    dbContext.Advertisements.Add(advertisement);
                    advertisements.Add(advertisement);
                }
                else
                {
                    advertisement.Subtitle = seed.Subtitle;
                    advertisement.CtaText = seed.CtaText;
                    advertisement.CtaUrl = seed.CtaUrl;
                    advertisement.IsActive = true;
                    advertisement.StartDate = today.AddDays(-7);
                    advertisement.EndDate = today.AddDays(60);
                }
            }
        }
    }
}
