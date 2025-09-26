using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/history")]
public sealed class HistoryController : ControllerBase
{
    private readonly HistoryStore _store;

    public HistoryController(HistoryStore store)
    {
        _store = store;
    }

    [HttpGet("{tag}")]
    public async Task<IResult> Get(string tag, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var data = await _store.QueryAsync(tag, from, to);
        return Results.Ok(data);
    }
}
