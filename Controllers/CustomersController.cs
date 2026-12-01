using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionConstants.BookingManage)]
public class CustomersController(BookingStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Customer>> Get() => Ok(store.Customers.OrderBy(c => c.FullName));

    [HttpGet("{id:int}")]
    public ActionResult<Customer> GetById(int id)
    {
        var customer = store.GetCustomer(id);
        return customer == null ? NotFound() : Ok(customer);
    }

    [HttpPost]
    public IActionResult Create([FromBody] Customer customer)
    {
        customer.Id = 0;
        var saved = store.SaveCustomer(customer);
        return saved == null
            ? Conflict(new { message = "Số điện thoại đã được sử dụng." })
            : CreatedAtAction(nameof(GetById), new { id = saved.Id }, saved);
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Customer customer)
    {
        if (store.GetCustomer(id) == null) return NotFound();
        customer.Id = id;
        var saved = store.SaveCustomer(customer);
        return saved == null
            ? Conflict(new { message = "Số điện thoại đã được sử dụng." })
            : Ok(saved);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => store.RemoveCustomer(id)
        ? NoContent()
        : Conflict(new { message = "Không tìm thấy khách hoặc khách đang có đặt phòng." });
}
