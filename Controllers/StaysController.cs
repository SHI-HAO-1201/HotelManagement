using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionConstants.StayManage)]
public class StaysController(StayServiceStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Stay>> GetStays([FromQuery] string? status, [FromQuery] string? query)
    {
        if (!string.IsNullOrWhiteSpace(query))
            return Ok(store.FindStays(query));

        return Ok(store.GetStays(status));
    }

    [HttpGet("{id:int}")]
    public ActionResult<Stay> GetStay(int id)
    {
        var stay = store.GetStayById(id);
        return stay == null ? NotFound() : Ok(stay);
    }

    [HttpPost("checkin/booking")]
    public IActionResult CheckInFromBooking([FromBody] CheckInBookingRequest request)
    {
        var stays = store.CheckInFromBooking(request.BookingId, request.RoomNumber, request.PrimaryIdentityNumber, request.Note, out var error);
        return stays.Count == 0 ? Conflict(new { message = error }) : Ok(stays);
    }

    [HttpPost("checkin/walkin")]
    public IActionResult CheckInWalkIn([FromBody] CheckInWalkInRequest request)
    {
        var stay = store.CheckInWalkIn(request.FullName, request.Phone, request.Email, request.IdentityNumber,
            request.RoomNumber, request.ExpectedCheckOut, request.Note, out var error);
        return stay == null ? Conflict(new { message = error }) : CreatedAtAction(nameof(GetStay), new { id = stay.Id }, stay);
    }

    [HttpPost("{id:int}/checkout")]
    public IActionResult CheckOut(int id, [FromBody] CheckoutStayRequest? request)
    {
        if (!store.CheckOut(id, request?.IdentityNumber, out var error, out var warning)) return BadRequest(new { message = error });
        if (!string.IsNullOrWhiteSpace(warning)) Response.Headers["X-Cleaning-Warning"] = "true";
        return NoContent();
    }

    // ---- KhachLuuTru (Stay Guests) ----

    [HttpGet("{stayId:int}/guests")]
    public ActionResult<IEnumerable<StayGuest>> GetGuests(int stayId)
    {
        if (store.GetStayById(stayId) == null) return NotFound();
        return Ok(store.GetGuests(stayId));
    }

    [HttpPost("{stayId:int}/guests")]
    public IActionResult AddGuest(int stayId, [FromBody] StayGuestRequest request)
    {
        var saved = store.SaveGuest(stayId, new StayGuest
        {
            FullName = request.FullName,
            IdentityNumber = request.IdentityNumber,
            Phone = request.Phone,
            DateOfBirth = request.DateOfBirth,
            Relationship = request.Relationship,
            Note = request.Note
        }, out var error);

        return saved == null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetGuests), new { stayId }, saved);
    }

    [HttpPut("{stayId:int}/guests/{guestId:int}")]
    public IActionResult UpdateGuest(int stayId, int guestId, [FromBody] StayGuestRequest request)
    {
        var saved = store.SaveGuest(stayId, new StayGuest
        {
            Id = guestId,
            FullName = request.FullName,
            IdentityNumber = request.IdentityNumber,
            Phone = request.Phone,
            DateOfBirth = request.DateOfBirth,
            Relationship = request.Relationship,
            Note = request.Note
        }, out var error);

        return saved == null ? BadRequest(new { message = error }) : Ok(saved);
    }

    [HttpDelete("{stayId:int}/guests/{guestId:int}")]
    public IActionResult DeleteGuest(int stayId, int guestId)
    {
        return store.DeleteGuest(stayId, guestId, out var error) ? NoContent() : BadRequest(new { message = error });
    }
}

public record CheckoutStayRequest([System.ComponentModel.DataAnnotations.Required] string IdentityNumber);

public record CheckInBookingRequest(int BookingId, int? RoomNumber, [StringLength(30)] string? PrimaryIdentityNumber, [StringLength(500)] string? Note);
public record CheckInWalkInRequest([Required, StringLength(120)] string FullName, [Required, Phone, StringLength(20)] string Phone,
    [EmailAddress, StringLength(160)] string? Email, [Required, StringLength(30)] string IdentityNumber,
    int RoomNumber, DateTime ExpectedCheckOut, [StringLength(500)] string? Note);
public record StayGuestRequest([Required, StringLength(120)] string FullName, [Required, StringLength(30)] string IdentityNumber,
    [Phone, StringLength(20)] string? Phone, DateTime? DateOfBirth, [StringLength(60)] string? Relationship, [StringLength(250)] string? Note);
