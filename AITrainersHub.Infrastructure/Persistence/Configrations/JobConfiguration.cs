using AITrainersHub.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AITrainersHub.Infrastructure.Persistence.Configurations
{
    public class JobConfiguration : IEntityTypeConfiguration<Job>
    {
        public void Configure(EntityTypeBuilder<Job> builder)
        {
            builder.ToTable("Jobs");
            builder.HasKey(j => j.Id);

            builder.Property(j => j.TitleEn)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(j => j.TitleAr)
                .HasMaxLength(250);

            builder.Property(j => j.SummaryEn)
                .HasMaxLength(600);

            builder.Property(j => j.SummaryAr)
                .HasMaxLength(600);

            builder.Property(j => j.DescriptionEn)
                .IsRequired()
                .HasColumnType("nvarchar(max)");

            builder.Property(j => j.DescriptionAr)
                .HasColumnType("nvarchar(max)");

            builder.Property(j => j.Location)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(j => j.ApplyUrl)
                .IsRequired()
                .HasMaxLength(1000);

            builder.Property(j => j.PayRange)
                .HasMaxLength(100);

            builder.Property(j => j.MaxHourlyRate)
                .HasPrecision(10, 2);

            builder.Property(j => j.RequiredSkills)
                .HasMaxLength(500);

            builder.Property(j => j.SupportedLanguages)
                .HasMaxLength(250);

            builder.Property(j => j.ExternalJobId)
                .HasMaxLength(200);

            builder.Property(j => j.SourceProvider)
                .HasMaxLength(50);

            builder.Property(j => j.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(j => j.ViewsCount)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(j => j.ApplyClicksCount)
                .IsRequired()
                .HasDefaultValue(0);

            // Synced jobs must be unique per platform when the provider supplies
            // an external identifier. Jobs without one are excluded from the
            // unique filtered index so manually entered jobs are still allowed.
            builder.HasIndex(j => new { j.PlatformId, j.ExternalJobId })
                .IsUnique()
                .HasFilter("[ExternalJobId] IS NOT NULL");

            builder.HasIndex(j => new { j.IsActive, j.PostedAt });
            builder.HasIndex(j => new { j.PlatformId, j.IsActive });
            builder.HasIndex(j => new { j.CategoryId, j.IsActive });
            builder.HasIndex(j => new { j.RequiresExperience, j.IsActive });
        }
    }
}
