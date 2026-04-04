using Microsoft.AspNetCore.Mvc;
using SynonymsSearchTool.Api.Dtos;
using SynonymsSearchTool.Api.Services;

namespace SynonymsSearchTool.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SynonymsController : ControllerBase
{
    private readonly ISynonymService _synonymService;

    public SynonymsController(ISynonymService synonymService)
    {
        _synonymService = synonymService;
    }

    [HttpPost]
    public IActionResult AddSynonyms([FromBody] AddSynonymsRequest request)
    {
        _synonymService.AddSynonyms(request.Word, request.Synonyms);
        return StatusCode(StatusCodes.Status201Created, new { message = "Synonyms added successfully." });
    }

    [HttpGet("{word}")]
    public ActionResult<SynonymsResponse> GetSynonyms([FromRoute] string word, [FromQuery] bool transitive = false)
    {
        // 404 means the word was never introduced into the graph. If it exists with zero synonyms, we still return 200 with an empty list.
        if (!_synonymService.ContainsWord(word))
        {
            throw new KeyNotFoundException($"Word '{word}' was not found.");
        }

        var synonyms = _synonymService.GetSynonyms(word, transitive);

        var response = new SynonymsResponse
        {
            Word = word,
            LookupMode = transitive ? "transitive" : "direct",
            Synonyms = synonyms
        };

        return Ok(response);
    }
}
