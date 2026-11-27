using AITrainersHub.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AITrainersHub.Infrastructure.Persistence.Configurations
{
    public class DailySiteStatConfiguration : IEntityTypeConfiguration<DailySiteStat>
    {
        public void Configure(EntityTypeBuilder<DailySiteStat> builder)
        {
            builder.ToTable("DailySiteStats");
            builder.HasKey(d => d.Id);

            builder.Property(d => d.Date)
                .IsRequired()
                .HasColumnType("date");

            // Exactly one statistics row per calendar day.
            builder.HasIndex(d => d.Date).IsUnique();
        }
    }
}
