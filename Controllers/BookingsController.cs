using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionConstants.BookingManage)]
public class BookingsController(BookingStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Booking>> Get() => Ok(store.Bookings.OrderByDescending(b => b.CreatedAt));

    [HttpGet("{id:int}")]
    public ActionResult<Booking> GetById(int id)
    {
        var booking = store.GetBooking(id);
        return booking == null ? NotFound() : Ok(booking);
    }

    [HttpPost]
    [AllowAnonymous]
    public IActionResult Create([FromBody] BookingRequest request)
    {
        var booking = store.CreateBooking(request.FullName, request.Phone, request.Email, request.CheckIn,
            request.CheckOut, request.RoomNumbers, request.Note, out var error, out var warning);
        if (booking == null) return Conflict(new { message = error });
        if (!string.IsNullOrWhiteSpace(warning)) Response.Headers["X-Cleaning-Warning"] = "true";
        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, booking);
    }

    [HttpPatch("{id:int}/status")]
    public IActionResult SetStatus(int id, [FromBody] BookingStatusRequest request)
    {
        if (request.Status is not ("Pending" or "Confirmed" or "Cancelled")) return BadRequest(new { message = "Trạng thái không hợp lệ." });
        if (store.SetStatus(id, request.Status, out var error)) return NoContent();
        return error != null && error.Contains("trùng lịch") ? Conflict(new { message = error }) : NotFound(new { message = error });
    }
}

public record BookingRequest([Required] string FullName, [Required, Phone] string Phone,
    [EmailAddress] string? Email, DateTime CheckIn, DateTime CheckOut,
    [MinLength(1)] List<int> RoomNumbers, string? Note);
public record BookingStatusRequest(string Status);
