using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.Application.Products.Dtos;
using StockManagement.Application.Products.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private static readonly HashSet<string> AllowedImageContentTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    private const long MaxProductImageFileSizeInBytes = 5 * 1024 * 1024;
    private const string UploadedImageSource = "Uploaded";

    private readonly IProductService _productService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;
    private readonly IWebHostEnvironment _environment;

    public ProductsController(
        IProductService productService,
        IOperationalAccessScopeProvider accessScopeProvider,
        IWebHostEnvironment environment)
    {
        _productService = productService;
        _accessScopeProvider = accessScopeProvider;
        _environment = environment;
    }

    [HttpGet]
    [Authorize(Policy = "RequireOperationalRole")]
    public async Task<ActionResult<IReadOnlyCollection<ProductDto>>> GetAll(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var products = await _productService.GetAllAsync(scope, cancellationToken);
        return Ok(products);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "RequireOperationalRole")]
    public async Task<ActionResult<ProductDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _productService.GetByIdAsync(id, scope, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<ProductDto>> Create(ProductUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _productService.CreateAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<ProductDto>> Update(Guid id, ProductUpsertDto request, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var currentProductResult = await _productService.GetByIdAsync(id, scope, cancellationToken);
        var result = await _productService.UpdateAsync(id, request, cancellationToken);

        if (result.IsSuccess &&
            currentProductResult.IsSuccess &&
            ShouldDeletePreviousUploadedImage(currentProductResult.Value!, result.Value!))
        {
            TryDeleteLocalProductImage(currentProductResult.Value!.ImageFileName);
        }

        return this.ToActionResult(result);
    }

    [HttpPost("{id:guid}/image")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    [RequestSizeLimit(MaxProductImageFileSizeInBytes)]
    public async Task<ActionResult<ProductDto>> UploadImage(Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("Product image file is required.");
        }

        if (file.Length > MaxProductImageFileSizeInBytes)
        {
            return BadRequest("Product image must be 5 MB or smaller.");
        }

        if (!AllowedImageContentTypes.Contains(file.ContentType))
        {
            return BadRequest("Only JPG, PNG, or WEBP product images are allowed.");
        }

        if (!await HasValidImageSignatureAsync(file, cancellationToken))
        {
            return BadRequest("Only JPG, PNG, or WEBP product images are allowed.");
        }

        var fileExtension = GetImageFileExtension(file);
        var fileName = $"{id:N}-{Guid.NewGuid():N}{fileExtension}";
        var uploadsDirectory = EnsureProductUploadDirectory();
        var filePath = Path.Combine(uploadsDirectory, fileName);

        await using (var stream = System.IO.File.Create(filePath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var imageUrl = BuildAbsoluteUrl($"/uploads/products/{fileName}");
        var result = await _productService.UpdateImageAsync(id, imageUrl, UploadedImageSource, fileName, cancellationToken);

        if (!result.IsSuccess)
        {
            TryDeleteLocalProductImage(fileName);
            return this.ToActionResult(result);
        }

        if (string.Equals(result.Value!.PreviousImageSource, UploadedImageSource, StringComparison.OrdinalIgnoreCase))
        {
            TryDeleteLocalProductImage(result.Value.PreviousImageFileName);
        }

        return Ok(result.Value.Product);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _productService.DeleteAsync(id, cancellationToken);
        return this.ToActionResult(result);
    }

    private string EnsureProductUploadDirectory()
    {
        var webRootPath = _environment.WebRootPath;

        if (string.IsNullOrWhiteSpace(webRootPath))
        {
            webRootPath = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        var uploadsDirectory = Path.Combine(webRootPath, "uploads", "products");
        Directory.CreateDirectory(uploadsDirectory);
        return uploadsDirectory;
    }

    private string BuildAbsoluteUrl(string relativePath)
    {
        return $"{Request.Scheme}://{Request.Host}{Request.PathBase}{relativePath}";
    }

    private void TryDeleteLocalProductImage(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return;
        }

        var filePath = Path.Combine(EnsureProductUploadDirectory(), fileName);

        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }

    private static bool ShouldDeletePreviousUploadedImage(ProductDto previousProduct, ProductDto updatedProduct) =>
        string.Equals(previousProduct.ImageSource, UploadedImageSource, StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(previousProduct.ImageFileName, updatedProduct.ImageFileName, StringComparison.OrdinalIgnoreCase);

    private static string GetImageFileExtension(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        return extension switch
        {
            ".jpg" or ".jpeg" when file.ContentType == "image/jpeg" => extension,
            ".png" when file.ContentType == "image/png" => extension,
            ".webp" when file.ContentType == "image/webp" => extension,
            _ => file.ContentType switch
            {
                "image/png" => ".png",
                "image/webp" => ".webp",
                _ => ".jpg"
            }
        };
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        return file.ContentType switch
        {
            "image/jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => bytesRead >= 8 &&
                header[0] == 0x89 &&
                header[1] == 0x50 &&
                header[2] == 0x4E &&
                header[3] == 0x47 &&
                header[4] == 0x0D &&
                header[5] == 0x0A &&
                header[6] == 0x1A &&
                header[7] == 0x0A,
            "image/webp" => bytesRead >= 12 &&
                header[0] == 0x52 &&
                header[1] == 0x49 &&
                header[2] == 0x46 &&
                header[3] == 0x46 &&
                header[8] == 0x57 &&
                header[9] == 0x45 &&
                header[10] == 0x42 &&
                header[11] == 0x50,
            _ => false
        };
    }
}
