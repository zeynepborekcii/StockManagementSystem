using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.Application.Categories.Dtos;
using StockManagement.Application.Categories.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public CategoriesController(
        ICategoryService categoryService,
        IOperationalAccessScopeProvider accessScopeProvider)
    {
        _categoryService = categoryService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet]
    [Authorize(Policy = "RequireOperationalRole")]
    public async Task<ActionResult<IReadOnlyCollection<CategoryDto>>> GetAll(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var categories = await _categoryService.GetAllAsync(scope, cancellationToken);
        return Ok(categories);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "RequireOperationalRole")]
    public async Task<ActionResult<CategoryDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetByIdAsync(id, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<CategoryDto>> Create(CategoryUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _categoryService.CreateAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<CategoryDto>> Update(Guid id, CategoryUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _categoryService.UpdateAsync(id, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.DeleteAsync(id, cancellationToken);
        return this.ToActionResult(result);
    }
}
