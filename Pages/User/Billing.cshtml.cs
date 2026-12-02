using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class BillingModel(BillingStore billingStore) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Query { get; set; }

    public List<Invoice> Results { get; private set; } = new();

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Billing" });

        if (!string.IsNullOrWhiteSpace(Query))
        {
            Results = billingStore.GetInvoices(query: Query);
            return Page();
        }

        if (User.HasPermission(PermissionConstants.DashboardView))
        {
            Results = billingStore.GetInvoices().Take(5).ToList();
        }
        else
        {
            var phone = User.FindFirstValue("customer_phone")?.Trim();
            Results = !string.IsNullOrWhiteSpace(phone)
                ? billingStore.GetInvoices(query: phone)
                : new List<Invoice>();
        }

        return Page();
    }
}
