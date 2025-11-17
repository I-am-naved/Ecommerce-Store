using System.ComponentModel.DataAnnotations;

namespace finalproject.Models
{
    public class CheckoutViewModel
    {
        [Required, MaxLength(100)]
        [Display(Name = "Full Name")]
        public string CustomerName { get; set; } = "";
        
        [Required, MaxLength(200)]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = "";
        
        [Required, MaxLength(500)]
        [Display(Name = "Shipping Address")]
        public string Address { get; set; } = "";
        
        [Required, MaxLength(20)]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; } = "";
        
        [Required]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "Credit Card";
        
        [MaxLength(50)]
        [Display(Name = "Card Holder Name")]
        public string CardHolderName { get; set; } = "";
        
        [MaxLength(19)]
        [Display(Name = "Card Number")]
        public string CardNumber { get; set; } = "";
        
        [MaxLength(5)]
        [Display(Name = "Expiry Date (MM/YY)")]
        public string CardExpiry { get; set; } = "";
        
        [MaxLength(4)]
        [Display(Name = "CVV")]
        public string CardCVV { get; set; } = "";
        
        public List<CartItemViewModel> CartItems { get; set; } = new List<CartItemViewModel>();
        public decimal Subtotal { get; set; }
        public decimal GstAmount { get; set; }
        public decimal DeliveryCharge { get; set; }
        public decimal TotalAmount { get; set; }
    }
}

