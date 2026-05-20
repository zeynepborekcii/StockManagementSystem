using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.API.Services;
using StockManagement.Application.Invoices.Dtos;
using StockManagement.Application.Invoices.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize(Policy = "RequireOperationalRole")]
public sealed class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public InvoicesController(
        IInvoiceService invoiceService,
        IOperationalAccessScopeProvider accessScopeProvider)
    {
        _invoiceService = invoiceService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet("sales")]
    public async Task<ActionResult<IReadOnlyCollection<InvoiceDto>>> GetSales(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var invoices = await _invoiceService.GetSalesAsync(scope, cancellationToken);
        return Ok(invoices);
    }

    [HttpGet("purchase")]
    public async Task<ActionResult<IReadOnlyCollection<InvoiceDto>>> GetPurchase(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var invoices = await _invoiceService.GetPurchaseAsync(scope, cancellationToken);
        return Ok(invoices);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _invoiceService.GetByIdAsync(id, scope, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> DownloadPdf(Guid id, [FromQuery] string? lang, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _invoiceService.GetByIdAsync(id, scope, cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        var invoice = result.Value!;
        var pdfLanguage = ResolvePdfLanguage(lang, Request.Headers.AcceptLanguage.ToString());
        var pdfBytes = InvoicePdfDocumentBuilder.Build(invoice, pdfLanguage);
        var fileName = $"{SanitizeFileName(invoice.InvoiceNumber)}.pdf";

        Response.Headers.ContentDisposition = $"attachment; filename=\"{fileName}\"; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Append("Access-Control-Expose-Headers", "Content-Disposition");

        return File(pdfBytes, "application/pdf", fileName);
    }

    private static string SanitizeFileName(string value)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(character => invalidCharacters.Contains(character) ? '-' : character));
    }

    private static string ResolvePdfLanguage(string? queryLanguage, string? acceptLanguage)
    {
        var requestedLanguage = !string.IsNullOrWhiteSpace(queryLanguage)
            ? queryLanguage
            : acceptLanguage?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();

        return requestedLanguage?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true ? "en" : "tr";
    }
}
