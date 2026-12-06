using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("ChiTietHoaDon")]
public class InvoiceDetail
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public int StayId { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal RoomCharge { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal ServiceCharge { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Surcharge { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Discount { get; set; }
    [Column(TypeName = "decimal(5,2)")] public decimal TaxRate { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Tax { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal TotalAmount { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal DepositApplied { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal AmountDue { get; set; }
    public Invoice? Invoice { get; set; }
    public Stay? Stay { get; set; }
}