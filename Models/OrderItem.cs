using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace finalproject.Models
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public int Quantity { get; set; }
        
        [Precision(16, 2)]
        public decimal Price { get; set; }
        
        [NotMapped]
        public decimal Subtotal => Price * Quantity;
    }
}

