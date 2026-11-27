namespace AITrainersHub.Domain.Enums
{
    /// <summary>
    /// Visitor analytics event types. Stored as a tinyint in the database.
    /// </summary>
    public static class VisitorEnums
    {
        public enum VisitorEventType : byte
        {
            SiteVisit = 1,
            JobView = 2,
            JobApplyClick = 3
        }
    }
}
