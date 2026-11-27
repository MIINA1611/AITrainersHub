namespace AITrainersHub.Domain.Models
{
    public class Job
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // الربط مع الجداول الموجودة عندك
        public Guid PlatformId { get; set; }
        public Platform Platform { get; set; } = null!;

        public Guid CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        // بيانات الوظيفة الأساسية
        public string TitleEn { get; set; } = string.Empty;
        public string? TitleAr { get; set; }
        public string? SummaryEn { get; set; }
        public string? SummaryAr { get; set; }
        public string DescriptionEn { get; set; } = string.Empty;
        public string? DescriptionAr { get; set; }
        public string Location { get; set; } = string.Empty;
        public string ApplyUrl { get; set; } = string.Empty;

        // حقول تشغيل لوجيك الفلاتر والبحث والترتيب
        public string? PayRange { get; set; }
        public decimal? MaxHourlyRate { get; set; }
        public string? RequiredSkills { get; set; }
        public string? SupportedLanguages { get; set; }
        public bool RequiresExperience { get; set; }
        public DateTime PostedAt { get; set; } = DateTime.UtcNow;

        // حقول الـ BackgroundService لمنع التكرار وإخفاء الوظائف المنتهية
        public string? ExternalJobId { get; set; }
        public string? SourceProvider { get; set; }
        public DateTime? LastSyncedAt { get; set; }
        public bool IsActive { get; set; } = true;

        // حقول إحصائيات الاهتمام بالوظيفة
        public int ViewsCount { get; set; }
        public int ApplyClicksCount { get; set; }

        public ICollection<VisitorActivityLog> ActivityLogs { get; set; } = new List<VisitorActivityLog>();

        /// <summary>
        /// Parameterless constructor used by Entity Framework Core only.
        /// </summary>
        private Job()
        {
        }

        /// <summary>
        /// Creates a new active job. Optional values are trimmed; blank optional
        /// values are stored as null.
        /// </summary>
        public Job(
            Guid platformId,
            Guid categoryId,
            string titleEn,
            string descriptionEn,
            string location,
            string applyUrl,
            string? titleAr = null,
            string? summaryEn = null,
            string? summaryAr = null,
            string? descriptionAr = null,
            string? payRange = null,
            decimal? maxHourlyRate = null,
            string? requiredSkills = null,
            string? supportedLanguages = null,
            bool requiresExperience = false,
            DateTime? postedAt = null,
            string? externalJobId = null,
            string? sourceProvider = null,
            DateTime? lastSyncedAt = null)
        {
            PlatformId = platformId;
            CategoryId = categoryId;
            TitleEn = titleEn.Trim();
            TitleAr = NormalizeOptional(titleAr);
            SummaryEn = NormalizeOptional(summaryEn);
            SummaryAr = NormalizeOptional(summaryAr);
            DescriptionEn = descriptionEn.Trim();
            DescriptionAr = NormalizeOptional(descriptionAr);
            Location = location.Trim();
            ApplyUrl = applyUrl.Trim();
            PayRange = NormalizeOptional(payRange);
            MaxHourlyRate = maxHourlyRate;
            RequiredSkills = NormalizeOptional(requiredSkills);
            SupportedLanguages = NormalizeOptional(supportedLanguages);
            RequiresExperience = requiresExperience;
            PostedAt = postedAt ?? DateTime.UtcNow;
            ExternalJobId = NormalizeOptional(externalJobId);
            SourceProvider = NormalizeOptional(sourceProvider);
            LastSyncedAt = lastSyncedAt;
            IsActive = true;
        }

        /// <summary>
        /// Applies manual admin edits. A null value means "keep the current value";
        /// an empty optional string clears the stored value.
        /// </summary>
        public void Update(
            Guid? platformId,
            Guid? categoryId,
            string? titleEn,
            string? titleAr,
            string? summaryEn,
            string? summaryAr,
            string? descriptionEn,
            string? descriptionAr,
            string? location,
            string? applyUrl,
            string? payRange,
            decimal? maxHourlyRate,
            string? requiredSkills,
            string? supportedLanguages,
            bool? requiresExperience,
            DateTime? postedAt,
            string? externalJobId,
            string? sourceProvider,
            bool? isActive)
        {
            PlatformId = platformId ?? PlatformId;
            CategoryId = categoryId ?? CategoryId;
            TitleEn = titleEn is null ? TitleEn : titleEn.Trim();
            TitleAr = titleAr is null ? TitleAr : NormalizeOptional(titleAr);
            SummaryEn = summaryEn is null ? SummaryEn : NormalizeOptional(summaryEn);
            SummaryAr = summaryAr is null ? SummaryAr : NormalizeOptional(summaryAr);
            DescriptionEn = descriptionEn is null ? DescriptionEn : descriptionEn.Trim();
            DescriptionAr = descriptionAr is null ? DescriptionAr : NormalizeOptional(descriptionAr);
            Location = location is null ? Location : location.Trim();
            ApplyUrl = applyUrl is null ? ApplyUrl : applyUrl.Trim();
            PayRange = payRange is null ? PayRange : NormalizeOptional(payRange);
            MaxHourlyRate = maxHourlyRate ?? MaxHourlyRate;
            RequiredSkills = requiredSkills is null ? RequiredSkills : NormalizeOptional(requiredSkills);
            SupportedLanguages = supportedLanguages is null ? SupportedLanguages : NormalizeOptional(supportedLanguages);
            RequiresExperience = requiresExperience ?? RequiresExperience;
            PostedAt = postedAt ?? PostedAt;
            ExternalJobId = externalJobId is null ? ExternalJobId : NormalizeOptional(externalJobId);
            SourceProvider = sourceProvider is null ? SourceProvider : NormalizeOptional(sourceProvider);
            IsActive = isActive ?? IsActive;
        }

        /// <summary>
        /// Applies a job payload received from an external job-board sync and
        /// refreshes the synchronization metadata. Synced jobs become active again.
        /// </summary>
        public void UpdateFromSync(
            Guid categoryId,
            string titleEn,
            string descriptionEn,
            string location,
            string applyUrl,
            string? titleAr = null,
            string? summaryEn = null,
            string? summaryAr = null,
            string? descriptionAr = null,
            string? payRange = null,
            decimal? maxHourlyRate = null,
            string? requiredSkills = null,
            string? supportedLanguages = null,
            bool requiresExperience = false,
            DateTime? postedAt = null,
            string? sourceProvider = null)
        {
            CategoryId = categoryId;
            TitleEn = titleEn.Trim();
            TitleAr = NormalizeOptional(titleAr);
            SummaryEn = NormalizeOptional(summaryEn);
            SummaryAr = NormalizeOptional(summaryAr);
            DescriptionEn = descriptionEn.Trim();
            DescriptionAr = NormalizeOptional(descriptionAr);
            Location = location.Trim();
            ApplyUrl = applyUrl.Trim();
            PayRange = NormalizeOptional(payRange);
            MaxHourlyRate = maxHourlyRate;
            RequiredSkills = NormalizeOptional(requiredSkills);
            SupportedLanguages = NormalizeOptional(supportedLanguages);
            RequiresExperience = requiresExperience;

            if (postedAt.HasValue)
            {
                PostedAt = postedAt.Value;
            }

            SourceProvider = NormalizeOptional(sourceProvider) ?? SourceProvider;
            LastSyncedAt = DateTime.UtcNow;
            IsActive = true;
        }

        public void Activate() => IsActive = true;

        public void Deactivate() => IsActive = false;

        public void SetActiveStatus(bool isActive) => IsActive = isActive;

        public void IncrementViews() => ViewsCount++;

        public void IncrementApplyClicks() => ApplyClicksCount++;

        private static string? NormalizeOptional(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
