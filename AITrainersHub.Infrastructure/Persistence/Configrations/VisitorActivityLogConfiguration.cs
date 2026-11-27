using AITrainersHub.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AITrainersHub.Infrastructure.Persistence.Configurations
{
    public class VisitorActivityLogConfiguration : IEntityTypeConfiguration<VisitorActivityLog>
    {
        public void Configure(EntityTypeBuilder<VisitorActivityLog> builder)
        {
            builder.ToTable("VisitorActivityLogs");
            builder.HasKey(v => v.Id);

            builder.Property(v => v.VisitorHash)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(v => v.EventType)
                .IsRequired()
                .HasConversion<byte>()
                .HasColumnType("tinyint");

            builder.Property(v => v.CreatedAt)
                .IsRequired();

            builder.HasOne(v => v.Job)
                .WithMany(j => j.ActivityLogs)
                .HasForeignKey(v => v.JobId)
                .OnDelete(DeleteBehavior.Cascade);

            // NoAction prevents SQL Server error 1785 by avoiding a second
            // cascade path from Platform through both Job and VisitorActivityLog.
            builder.HasOne(v => v.Platform)
                .WithMany()
                .HasForeignKey(v => v.PlatformId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasIndex(v => new { v.VisitorHash, v.EventType, v.CreatedAt });
            builder.HasIndex(v => new { v.JobId, v.EventType, v.CreatedAt });
        }
    }
}
