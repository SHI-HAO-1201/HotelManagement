using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController(BookingStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Booking>> Get() => Ok(store.Bookings.OrderByDescending(b => b.CreatedAt));

    [HttpPost]
    public IActionResult Create([FromBody] BookingRequest request)
    {
        var booking = store.CreateBooking(request.FullName, request.Phone, request.Email, request.CheckIn,
            request.CheckOut, request.RoomNumbers, request.Note, out var error);
        return booking == null ? Conflict(new { message = error }) : CreatedAtAction(nameof(Get), new { id = booking.Id }, booking);
    }

    [HttpPatch("{id:int}/status")]
    public IActionResult SetStatus(int id, [FromBody] BookingStatusRequest request)
    {
        if (request.Status is not ("Pending" or "Confirmed" or "Cancelled")) return BadRequest(new { message = "Trạng thái không hợp lệ." });
        return store.SetStatus(id, request.Status) ? NoContent() : NotFound();
    }
}

public record BookingRequest([Required] string FullName, [Required, Phone] string Phone,
    [EmailAddress] string? Email, DateTime CheckIn, DateTime CheckOut,
    [MinLength(1)] List<int> RoomNumbers, string? Note);
public record BookingStatusRequest(string Status);
