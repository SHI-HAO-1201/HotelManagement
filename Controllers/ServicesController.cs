using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionConstants.ServiceManage)]
public class ServicesController(StayServiceStore store) : ControllerBase
{
    // ---- LoaiDichVu (Service Categories) ----

    [HttpGet("categories")]
    public ActionResult<IEnumerable<ServiceCategory>> GetCategories() => Ok(store.GetCategories());

    [HttpPost("categories")]
    public IActionResult CreateCategory([FromBody] ServiceCategoryRequest request)
    {
        var saved = store.SaveCategory(new ServiceCategory
        {
            Name = request.Name,
            Description = request.Description,
            IsActive = request.IsActive
        }, out var error);

        return saved == null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetCategories), new { id = saved.Id }, saved);
    }

    [HttpPut("categories/{id:int}")]
    public IActionResult UpdateCategory(int id, [FromBody] ServiceCategoryRequest request)
    {
        var saved = store.SaveCategory(new ServiceCategory
        {
            Id = id,
            Name = request.Name,
            Description = request.Description,
            IsActive = request.IsActive
        }, out var error);

        return saved == null ? BadRequest(new { message = error }) : Ok(saved);
    }

    [HttpDelete("categories/{id:int}")]
    public IActionResult DeleteCategory(int id)
    {
        return store.DeleteCategory(id, out var error) ? NoContent() : BadRequest(new { message = error });
    }

    // ---- DichVu (Service Items) ----

    [HttpGet]
    public ActionResult<IEnumerable<ServiceItem>> GetServices([FromQuery] int? categoryId, [FromQuery] bool activeOnly = false)
        => Ok(store.GetServices(categoryId, activeOnly));

    [HttpPost]
    public IActionResult CreateService([FromBody] ServiceItemRequest request)
    {
        var saved = store.SaveService(new ServiceItem
        {
            CategoryId = request.CategoryId,
            Name = request.Name,
            UnitPrice = request.UnitPrice,
            Unit = request.Unit,
            Description = request.Description,
            IsActive = request.IsActive
        }, out var error);

        return saved == null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetServices), new { id = saved.Id }, saved);
    }

    [HttpPut("{id:int}")]
    public IActionResult UpdateService(int id, [FromBody] ServiceItemRequest request)
    {
        var saved = store.SaveService(new ServiceItem
        {
            Id = id,
            CategoryId = request.CategoryId,
            Name = request.Name,
            UnitPrice = request.UnitPrice,
            Unit = request.Unit,
            Description = request.Description,
            IsActive = request.IsActive
        }, out var error);

        return saved == null ? BadRequest(new { message = error }) : Ok(saved);
    }

    [HttpDelete("{id:int}")]
    public IActionResult DeleteService(int id)
    {
        return store.DeleteService(id, out var error) ? NoContent() : BadRequest(new { message = error });
    }

    // ---- SuDungDichVu (Service Usages) ----

    [HttpGet("usages")]
    public ActionResult<IEnumerable<ServiceUsage>> GetUsages([FromQuery] int? stayId) => Ok(store.GetUsages(stayId));

    [HttpPost("usages")]
    public IActionResult AddUsage([FromBody] ServiceUsageRequest request)
    {
        var usage = store.AddUsage(request.StayId, request.ServiceItemId, request.Quantity, request.Note, request.Status ?? "Completed", out var error);
        return usage == null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetUsages), new { stayId = usage.StayId }, usage);
    }

    [HttpPatch("usages/{id:int}/status")]
    public IActionResult UpdateUsageStatus(int id, [FromBody] ServiceUsageStatusRequest request)
    {
        return store.UpdateUsageStatus(id, request.Status, out var error) ? NoContent() : BadRequest(new { message = error });
    }
}

public record ServiceCategoryRequest([Required, StringLength(100)] string Name, [StringLength(300)] string? Description, bool IsActive = true);
public record ServiceItemRequest(int CategoryId, [Required, StringLength(120)] string Name, [Range(0, 100000000)] decimal UnitPrice, [Required, StringLength(40)] string Unit, [StringLength(400)] string? Description, bool IsActive = true);
public record ServiceUsageRequest(int StayId, int ServiceItemId, [Range(1, 100)] int Quantity, [StringLength(300)] string? Note, string? Status);
public record ServiceUsageStatusRequest([Required] string Status);
