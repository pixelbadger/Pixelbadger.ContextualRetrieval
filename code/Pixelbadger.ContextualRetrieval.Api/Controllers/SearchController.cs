using MediatR;
using Microsoft.AspNetCore.Mvc;
using PixelBadger.ContextualRetrieval.Api.Dtos;
using PixelBadger.ContextualRetrieval.Application.Commands.Search;
using PixelBadger.ContextualRetrieval.Application.Dtos;

namespace PixelBadger.ContextualRetrieval.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<SearchController> _logger;

    public SearchController(IMediator mediator, ILogger<SearchController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<SearchResponseDto>> Search([FromQuery] string query, [FromQuery] int topK = 5)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return BadRequest(new SearchResponseDto
                {
                    Query = query,
                    Results = new List<SearchResultDto>(),
                    TotalResults = 0
                });
            }

            _logger.LogInformation("Searching for: {Query}", query);

            SearchResponse response = await _mediator.Send(new SearchRequest
            {
                Query = query,
                TopK = topK
            });

            return Ok(new SearchResponseDto
            {
                Query = query,
                Results = response.Results,
                TotalResults = response.TotalResults
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching documents");
            return StatusCode(500, new SearchResponseDto
            {
                Query = query,
                Results = new List<SearchResultDto>(),
                TotalResults = 0
            });
        }
    }
}