namespace AITrainerHub.Presentation
{
    /// <summary>
    /// Shared option lists used by the public and admin job filters.
    /// </summary>
    public static class JobFilterOptions
    {
        public static IReadOnlyList<string> Languages { get; } = new[]
        {
            "Arabic",
            "English",
            "French",
            "Spanish",
            "German",
            "Portuguese",
            "Italian",
            "Turkish",
            "Hindi",
            "Urdu",
            "Chinese",
            "Japanese",
            "Korean",
            "Russian"
        };

        public static IReadOnlyList<string> SourceProviders { get; } = new[]
        {
            "Greenhouse",
            "Ashby",
            "Lever",
            "Braintrust",
            "UniversalWeb"
        };

        public static IReadOnlyList<int> PageSizes { get; } = new[] { 6, 12, 24, 48 };
    }
}
