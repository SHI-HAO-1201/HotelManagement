using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class ReviewsModel(BillingStore billingStore) : PageModel
{
    public List<ServiceReview> Reviews { get; private set; } = new();
    public double AvgOverall { get; private set; }
    public double AvgRoom { get; private set; }
    public double AvgService { get; private set; }
    public int PendingReplyCount { get; private set; }

    [BindProperty(SupportsGet = true)]
    public int? MinRating { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool PendingOnly { get; set; }

    [TempData]
    public string? FlashMessage { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public void OnGet()
    {
        var all = billingStore.GetReviews();
        if (all.Count > 0)
        {
            AvgOverall = Math.Round(all.Average(r => r.OverallRating), 1);
            AvgRoom = Math.Round(all.Average(r => r.RoomRating), 1);
            AvgService = Math.Round(all.Average(r => r.ServiceRating), 1);
            PendingReplyCount = all.Count(r => string.IsNullOrWhiteSpace(r.AdminReply));
        }

        Reviews = billingStore.GetReviews(MinRating, PendingOnly ? true : null);
    }

    public IActionResult OnPostReply(int reviewId, string reply)
    {
        if (!billingStore.ReplyReview(reviewId, reply, out var error))
            FlashError = error ?? "Không thể gửi phản hồi.";
        else
            FlashMessage = "Đã gửi phản hồi tới đánh giá của khách hàng.";

        return RedirectToPage(new { MinRating, PendingOnly });
    }
}
