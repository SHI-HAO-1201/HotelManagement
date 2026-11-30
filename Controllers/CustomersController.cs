using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController(BookingStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Customer>> Get() => Ok(store.Customers.OrderBy(c => c.FullName));
}
