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

    public void OnGet()
    {
        Results = string.IsNullOrWhiteSpace(Query)
            ? billingStore.GetInvoices().Take(3).ToList()
            : billingStore.GetInvoices(query: Query);
    }
}
