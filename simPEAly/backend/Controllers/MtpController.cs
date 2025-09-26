using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/mtp")]
public sealed class MtpController : ControllerBase
{
    private readonly MtpDocumentationService _docs;

    public MtpController(MtpDocumentationService docs)
    {
        _docs = docs;
    }

    [HttpPost("upload")] 
    public async Task<IResult> Upload([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0) return Results.BadRequest("No file uploaded");
        using var s = file.OpenReadStream();
        var res = await _docs.ValidateAsync(s);
        return Results.Ok(res);
    }

    [HttpPost("doc.html")]
    public async Task<IActionResult> DocHtml([FromForm] IFormFile file)
    {
        using var s = file.OpenReadStream();
        var html = await _docs.GenerateHtmlAsync(s);
        return Content(html, "text/html");
    }

    [HttpPost("doc.pdf")]
    public async Task<IActionResult> DocPdf([FromForm] IFormFile file)
    {
        using var s = file.OpenReadStream();
        var pdf = await _docs.GeneratePdfAsync(s);
        return File(pdf, "application/pdf", "mtp_report.pdf");
    }
}
