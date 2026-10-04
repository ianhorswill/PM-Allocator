using System.Text.Json;

namespace PM_Allocator.Allocator
{
    public record ProjectConfig
    {
        public string? ApplicantBidFile { get; init; }

        /// <summary>
        /// Column of applicant bids file to use as ID.
        /// </summary>
        public required string IDColumn { get; init; }

        /// <summary>
        /// Column to use as a human-readable ID in the visualization, if different from IDColumn.
        /// </summary>
        public string? VisualizationIDColumn { get; init; }

        public required string InstructorBidColumn { get; init; }

        /// <summary>
        /// Columns for the Assignments sheet
        /// </summary>
        public required string[] OutputColumns { get; init; }

        /// <summary>
        /// Columns for the unsuccessful applicants sheet
        /// </summary>
        public required string[] UnsuccessfulColumns { get; init; }

        public string? OutputFile { get; init; }

        public required CoursesFileConfig CoursesConfig { get; init; }

        public int? SolverThreads;

        public string? ASPFile { get; init; }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Reads a ProjectConfig from a JSON file.
        /// </summary>
        /// <param name="filePath">Path to the JSON file.</param>
        /// <returns>The deserialized ProjectConfig.</returns>
        public static ProjectConfig ReadFromJson(string filePath)
        {
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<ProjectConfig>(json, JsonOptions)
                ?? throw new InvalidOperationException("Failed to deserialize ProjectConfig from JSON.");
        }

        /// <summary>
        /// Reads a ProjectConfig from a JSON file asynchronously.
        /// </summary>
        /// <param name="filePath">Path to the JSON file.</param>
        /// <returns>The deserialized ProjectConfig.</returns>
        public static async Task<ProjectConfig> ReadFromJsonAsync(string filePath)
        {
            await using var stream = File.OpenRead(filePath);
            return await JsonSerializer.DeserializeAsync<ProjectConfig>(stream, JsonOptions)
                ?? throw new InvalidOperationException("Failed to deserialize ProjectConfig from JSON.");
        }
    }
}
