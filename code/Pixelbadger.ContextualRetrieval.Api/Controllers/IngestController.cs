using MediatR;
using Microsoft.AspNetCore.Mvc;
using PixelBadger.ContextualRetrieval.Api.Dtos;
using PixelBadger.ContextualRetrieval.Application.Commands;
using PixelBadger.ContextualRetrieval.Application.Commands.Ingest;

namespace PixelBadger.ContextualRetrieval.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IngestController : ControllerBase
{
    private readonly IMediator _mediator;

    public IngestController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<IngestResponseDto>> IngestDocument([FromBody] IngestRequest request)
    {
        IngestResponse ingestResponse = await _mediator.Send(new IngestRequest
        {
            Content = request.Content,
            FileName = request.FileName
        });

        IngestResponseDto dto = new()
        {
            Message = ingestResponse.Message
        };

        switch (ingestResponse.Status)
        {
            case Status.Success:
                return Ok(dto);
            case Status.ValidationError:
                return BadRequest(dto);
            case Status.SystemError:
            default:
                return StatusCode(500, dto);
        }
    }
}