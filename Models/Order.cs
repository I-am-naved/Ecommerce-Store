using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace finalproject.Models
{
    public class Order
    {
        public int Id { get; set; }
        
        [Required, MaxLength(100)]
        public string CustomerName { get; set; } = "";
        
        [Required, MaxLength(200)]
        public string Email { get; set; } = "";
        
        [Required, MaxLength(500)]
        public string Address { get; set; } = "";
        
        [Required, MaxLength(20)]
        public string Phone { get; set; } = "";
        
        [Precision(16, 2)]
        public decimal TotalAmount { get; set; }
        
        [MaxLength(50)]
        public string PaymentMethod { get; set; } = "";
        
        [MaxLength(50)]
        public string CardHolderName { get; set; } = "";
        
        [MaxLength(19)]
        public string CardLastFour { get; set; } = "";
        
        public int? UserId { get; set; }
        public User? User { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public List<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}

