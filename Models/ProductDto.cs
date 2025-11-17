using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace finalproject.Models
{
    public class ProductDto
    {
        [Required,MaxLength(100)]
        public string Name { get; set; } = "";

        [Required,MaxLength(100)]
        public string Brand { get; set; } = "";

        [Required, MaxLength(100)]
        public string Categoory { get; set; } = "";
        [Required]
        public decimal Price { get; set; }
        [Required]
        public string Description { get; set; } = "";

       
        // Use the built-in IFormFile so Razor renders a file input and model binding works for uploads
        public IFormFile? ImageFile { get; set; }

    }
}
