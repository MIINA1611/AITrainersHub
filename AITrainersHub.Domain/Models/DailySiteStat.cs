namespace AITrainersHub.Domain.Models
{
    public class DailySiteStat
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateOnly Date { get; set; }
        public int UniqueVisitorsCount { get; set; }
        public int TotalPageViews { get; set; }
        public int TotalJobApplyClicks { get; set; }

        /// <summary>
        /// Parameterless constructor used by Entity Framework Core only.
        /// </summary>
        private DailySiteStat()
        {
        }

        public DailySiteStat(DateOnly date)
        {
            Date = date;
        }

        /// <summary>
        /// Registers a visitor's first visit of the day: one unique visitor and
        /// one page view.
        /// </summary>
        public void RecordUniqueVisit()
        {
            UniqueVisitorsCount++;
            TotalPageViews++;
        }

        /// <summary>
        /// Registers an additional page view for an already counted daily visitor.
        /// </summary>
        public void RecordPageView()
        {
            TotalPageViews++;
        }

        public void RecordJobApplyClick()
        {
            TotalJobApplyClicks++;
        }
    }
}
