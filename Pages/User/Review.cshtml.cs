using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class ReviewModel(BillingStore billingStore, StayServiceStore stayStore) : PageModel
{
    public List<ServiceReview> Reviews { get; private set; } = new();
    public List<Stay> RecentStays { get; private set; } = new();

    [BindProperty]
    public ReviewInput Input { get; set; } = new();

    [TempData]
    public string? FlashMessage { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public void OnGet()
    {
        LoadData();
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            LoadData();
            return Page();
        }

        billingStore.AddReview(
            Input.StayCode ?? "",
            Input.CustomerName,
            Input.CustomerPhone,
            Input.RoomRating,
            Input.ServiceRating,
            Input.OverallRating,
            Input.Comment,
            out var error);

        if (error != null)
        {
            FlashError = error;
            LoadData();
            return Page();
        }

        FlashMessage = "Cảm ơn bạn đã gửi đánh giá! Phản hồi của bạn giúp Aurelia Grand phục vụ tốt hơn.";
        return RedirectToPage();
    }

    private void LoadData()
    {
        Reviews = billingStore.GetReviews();
        RecentStays = stayStore.GetStays().Take(10).ToList();
    }

    public class ReviewInput
    {
        [StringLength(24)]
        public string? StayCode { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên của bạn."), StringLength(120)]
        public string CustomerName { get; set; } = "";

        [StringLength(20)]
        public string? CustomerPhone { get; set; }

        [Range(1, 5)]
        public int RoomRating { get; set; } = 5;

        [Range(1, 5)]
        public int ServiceRating { get; set; } = 5;

        [Range(1, 5)]
        public int OverallRating { get; set; } = 5;

        [Required(ErrorMessage = "Vui lòng nhập nội dung nhận xét."), StringLength(1000)]
        public string Comment { get; set; } = "";
    }
}
