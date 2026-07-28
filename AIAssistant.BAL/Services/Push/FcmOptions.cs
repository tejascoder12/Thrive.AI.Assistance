namespace AIAssistant.BAL.Services.Push
{
    public class FcmOptions
    {
        public const string SectionName = "Fcm";

        /// <summary>
        /// Path to a Firebase service account JSON file
        /// (downloaded from Firebase Console -> Project settings -> Service accounts).
        /// Relative paths are resolved against ContentRoot.
        /// </summary>
        public string ServiceAccountJsonPath { get; set; } = string.Empty;

        /// <summary>
        /// Firebase project id. Falls back to "project_id" inside the service account JSON.
        /// </summary>
        public string ProjectId { get; set; } = string.Empty;

        public bool Enabled { get; set; } = true;
        public int TimeoutSeconds { get; set; } = 15;
    }
}
