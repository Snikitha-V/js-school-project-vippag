using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/alarms")]
public sealed class AlarmsController : ControllerBase
{
    private readonly AlarmEngine _engine;

    public AlarmsController(AlarmEngine engine)
    {
        _engine = engine;
    }

    [HttpGet]
    public IResult List() => Results.Ok(_engine.GetActive());
}
