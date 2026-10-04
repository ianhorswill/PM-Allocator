using System.Text.Json;

namespace PM_Allocator.Allocator
{
    public record CoursesFileConfig
    {
        public required string Path { get; init; }
        public string? NameColumn { get; init; }
        public string? CountColumn { get; init; }
        public string? BidFileColumn { get; init; }
        public string? ApplicantBidColumn { get; init; }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Reads a CoursesFileConfig from a JSON file.
        /// </summary>
        /// <param name="filePath">Path to the JSON file.</param>
        /// <returns>The deserialized CoursesFileConfig.</returns>
        public static CoursesFileConfig ReadFromJson(string filePath)
        {
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<CoursesFileConfig>(json, JsonOptions)
                ?? throw new InvalidOperationException("Failed to deserialize CoursesFileConfig from JSON.");
        }

        /// <summary>
        /// Reads a CoursesFileConfig from a JSON file asynchronously.
        /// </summary>
        /// <param name="filePath">Path to the JSON file.</param>
        /// <returns>The deserialized CoursesFileConfig.</returns>
        public static async Task<CoursesFileConfig> ReadFromJsonAsync(string filePath)
        {
            await using var stream = File.OpenRead(filePath);
            return await JsonSerializer.DeserializeAsync<CoursesFileConfig>(stream, JsonOptions)
                ?? throw new InvalidOperationException("Failed to deserialize CoursesFileConfig from JSON.");
        }
    }
}
