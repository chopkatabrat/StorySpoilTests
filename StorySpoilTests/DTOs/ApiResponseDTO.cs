using System.Text.Json.Serialization;

namespace StorySpoilTests.DTOs;

public class ApiResponseDTO
{
    [JsonPropertyName("msg")]
    public string? Msg { get; set; }

    [JsonPropertyName("storyId")]
    public string? StoryId { get; set; }
}
