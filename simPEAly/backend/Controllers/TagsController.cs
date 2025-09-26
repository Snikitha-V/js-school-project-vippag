using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/tags")]
public sealed class TagsController : ControllerBase
{
    private readonly TagSimulationService _sim;

    public TagsController(TagSimulationService sim)
    {
        _sim = sim;
    }

    [HttpGet]
    public IResult List() => Results.Ok(_sim.Tags.Select(t => new { t.Name, t.DataType, t.LastValue }));
}
