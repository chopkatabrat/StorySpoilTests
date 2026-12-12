using System.Text.Json.Serialization;

namespace StorySpoilTests.DTOs;

public class StoryDTO
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}
