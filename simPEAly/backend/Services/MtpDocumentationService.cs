using System.Text;
using System.Xml.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace backend.Services;

public sealed class MtpDocumentationService
{
    public async Task<MtpValidationResult> ValidateAsync(Stream amlStream)
    {
        var doc = await XDocument.LoadAsync(amlStream, LoadOptions.None, CancellationToken.None);
        var errors = new List<string>();
        var warnings = new List<string>();

        var nodes = doc.Descendants().Where(e => e.Name.LocalName.Equals("Object", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("Variable", StringComparison.OrdinalIgnoreCase)).ToList();
        if (nodes.Count == 0) warnings.Add("No OPC UA nodes found in AML.");

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in nodes)
        {
            var name = n.Attribute("Name")?.Value ?? n.Attribute("name")?.Value;
            if (string.IsNullOrWhiteSpace(name)) warnings.Add("Node without name attribute.");
            else if (!names.Add(name)) errors.Add($"Duplicate node name: {name}");
        }

        return new MtpValidationResult(errors.Count == 0, warnings, errors);
    }

    public async Task<string> GenerateHtmlAsync(Stream amlStream)
    {
        amlStream.Position = 0;
        var doc = await XDocument.LoadAsync(amlStream, LoadOptions.None, CancellationToken.None);
        var nodes = doc.Descendants().Select(e => new
        {
            Name = e.Attribute("Name")?.Value ?? e.Attribute("name")?.Value,
            Type = e.Name.LocalName,
            Path = e.GetAbsoluteXPath()
        }).Where(x => !string.IsNullOrWhiteSpace(x.Name)).ToList();

        var sb = new StringBuilder();
        sb.Append("<html><head><meta charset='utf-8'><title>MTP Report</title>");
        sb.Append("<style>body{font-family:Segoe UI,Arial;margin:24px} table{border-collapse:collapse;width:100%} td,th{border:1px solid #ccc;padding:8px}</style></head><body>");
        sb.Append("<h1>MTP Report</h1><table><tr><th>Name</th><th>Type</th><th>XPath</th></tr>");
        foreach (var n in nodes)
        {
            sb.Append($"<tr><td>{System.Net.WebUtility.HtmlEncode(n.Name)}</td><td>{n.Type}</td><td><code>{System.Net.WebUtility.HtmlEncode(n.Path)}</code></td></tr>");
        }
        sb.Append("</table></body></html>");
        return sb.ToString();
    }

    public async Task<byte[]> GeneratePdfAsync(Stream amlStream)
    {
        var html = await GenerateHtmlAsync(amlStream);
        // Simple conversion using QuestPDF by embedding HTML as text blocks
        var lines = html.Split('\n');
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(20);
                page.Size(PageSizes.A4);
                page.Content().Column(col =>
                {
                    col.Spacing(6);
                    col.Item().Text("MTP Report").FontSize(20).Bold();
                    foreach (var l in lines)
                    {
                        col.Item().Text(l);
                    }
                });
            });
        });
        return doc.GeneratePdf();
    }
}

public static class XElementExtensions
{
    public static string GetAbsoluteXPath(this XElement element)
    {
        var ancestors = element.AncestorsAndSelf().Reverse();
        return "/" + string.Join("/", ancestors.Select(x => x.Name.LocalName));
    }
}

public sealed record MtpValidationResult(bool Ok, List<string> Warnings, List<string> Errors);
