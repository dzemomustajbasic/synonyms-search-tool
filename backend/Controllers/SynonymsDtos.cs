using System.ComponentModel.DataAnnotations;

namespace SynonymsSearchTool.Api.Dtos;

public sealed class AddSynonymsRequest
{
    [Required]
    [MinLength(1)]
    public string Word { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public IReadOnlyCollection<string> Synonyms { get; set; } = Array.Empty<string>();
}

public sealed class SynonymsResponse
{
    public string Word { get; init; } = string.Empty;

    public string LookupMode { get; init; } = string.Empty;

    public IReadOnlyCollection<string> Synonyms { get; init; } = Array.Empty<string>();
}
