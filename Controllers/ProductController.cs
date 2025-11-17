using finalproject.Models;
using finalproject.Services;
using finalproject.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace finalproject.Controllers
{
    
    public class ProductController : Controller
    {
        private readonly ApplicationDBContext context;
        private readonly IWebHostEnvironment environment;
        private readonly ILogger<ProductController> logger;
        private readonly IEmailService emailService;
        public ProductController(ApplicationDBContext context,IWebHostEnvironment environment, ILogger<ProductController> logger, IEmailService emailService) 
        {
            this.context = context;
            this.environment = environment;
            this.logger = logger;
            this.emailService = emailService;
        }

        public IActionResult Index()
        {
            try
            {
                var products = context.Products.OrderByDescending(p=>p.Id).ToList();
                return View(products);
            }
            catch (System.Exception ex)
            {
                // Log and return problem details to help diagnose the issue during development
                logger.LogError(ex, "Error loading products in Index action");
                return Problem(detail: ex.ToString(), title: "Error loading products");
            }
        }

        public IActionResult Create()
        {
            ViewBag.Categories = CategoryHelper.GetAllCategories();
            return View();
        }
        [HttpPost]
        public IActionResult Create(ProductDto productDto)
        {
            if(productDto.ImageFile == null)
            {
                ModelState.AddModelError("ImageFile", "Product image is required.");
            }
            if(!ModelState.IsValid)
            {
                ViewBag.Categories = CategoryHelper.GetAllCategories();
                return View(productDto);
            }

            // Save the image file to wwwroot/images
            string newFileName = DateTime.Now.ToString("yyyyMMddHHmmssfff");
            newFileName+=Path.GetExtension(productDto.ImageFile!.FileName);

            string imageFullPath=environment.WebRootPath+"/products/"+newFileName;
            using(var stream=System.IO.File.Create(imageFullPath))
            {
                productDto.ImageFile.CopyTo(stream);
            }

            // save product to database
            Product product = new Product()
            {
                Name = productDto.Name,
                Brand = productDto.Brand,
                Categoory = productDto.Categoory,
                Price = productDto.Price,
                Description = productDto.Description,
                ImageFileName = newFileName,
                CreatedAt = DateTime.Now
            };
            context.Products.Add(product);
            context.SaveChanges(); //save the modification
            // Redirect to Index on this controller
            return RedirectToAction("Index");
        }
        public IActionResult Edit(int id) 
        {
            var product = context.Products.Find(id);
            if (product == null) {
                return RedirectToAction("Index", "Product");
            }
            var productDto = new ProductDto()
            {
                Name = product.Name,
                Brand=product.Brand,
                Categoory=product.Categoory,
                Price=product.Price,
                Description=product.Description,
            };
            ViewBag.Categories = CategoryHelper.GetAllCategories();
            ViewData["ProductId"] = product.Id;
            ViewData["ImageFileName"] = product.ImageFileName;
            ViewData["CreatedAt"] = product.CreatedAt.ToString("MM/dd/yyyy");
            return View(productDto);
        }

        [HttpPost]
        public IActionResult Edit(int id, ProductDto productDto)
        {
            var product = context.Products.Find(id);

            if (product == null)
            {
                return RedirectToAction("Index", "Product");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = CategoryHelper.GetAllCategories();
                ViewData["ProductId"] = product.Id;
                ViewData["ImageFileName"] = product.ImageFileName;
                ViewData["CreatedAt"] = product.CreatedAt.ToString("MM/dd/yyyy");
                return View(productDto);
            }
            // If a new image file is uploaded, save it

            string newFileName = product.ImageFileName;
            if (productDto.ImageFile != null)
            {
                newFileName = DateTime.Now.ToString("yyyyMMddHHmmssfff");
                newFileName += Path.GetExtension(productDto.ImageFile.FileName);
                string imageFullPath = environment.WebRootPath + "/products/" + newFileName;
                using (var stream = System.IO.File.Create(imageFullPath))
                {
                    productDto.ImageFile.CopyTo(stream);
                }

                // Optionally, delete the old image file here if needed

                string oldImageFullPath = environment.WebRootPath + "/products/" + product.ImageFileName;
                System.IO.File.Delete(oldImageFullPath);
            }
            // Update product in the database
                product.Name = productDto.Name;
                product.Brand = productDto.Brand;
                product.Categoory = productDto.Categoory;
                product.Price = productDto.Price;
                product.Description = productDto.Description;
                product.ImageFileName = newFileName;

                context.SaveChanges(); // Save the modifications
                return RedirectToAction("Index");

        }

        public IActionResult Orders()
        {
            try
            {
                var orders = context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .OrderByDescending(o => o.Id)
                    .ToList();
                return View(orders);
            }
            catch (System.Exception ex)
            {
                logger.LogError(ex, "Error loading orders in Orders action");
                return Problem(detail: ex.ToString(), title: "Error loading orders");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendDelayEmail(int id, string? note)
        {
            try
            {
                var order = context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .FirstOrDefault(o => o.Id == id);
                if (order == null)
                {
                    TempData["AlertError"] = $"Order #{id} not found.";
                    return RedirectToAction(nameof(Orders));
                }

                await emailService.SendOrderDelayUpdateEmailAsync(order.Email, order.CustomerName, order, note);
                TempData["AlertSuccess"] = $"Delay update email sent to {order.Email} for Order #{order.Id}.";
            }
            catch (System.Exception ex)
            {
                logger.LogError(ex, "Failed to send delay email for order {OrderId}", id);
                TempData["AlertError"] = "Failed to send delay update email. Please try again.";
            }
            return RedirectToAction(nameof(Orders));
        }

        public IActionResult Details(int id)
        {
            var product = context.Products.Find(id);
            if (product == null)
            {
                return RedirectToAction("Index");
            }
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var product = context.Products.Find(id);
            if (product == null)
            {
                return RedirectToAction("Index");
            }
            
            try
            {
                // Delete the image file if it exists
                if (!string.IsNullOrEmpty(product.ImageFileName))
                {
                    string imageFullPath = environment.WebRootPath + "/products/" + product.ImageFileName;
                    if (System.IO.File.Exists(imageFullPath))
                    {
                        System.IO.File.Delete(imageFullPath);
                    }
                }
                
                context.Products.Remove(product);
                context.SaveChanges();
                TempData["SuccessMessage"] = $"Product '{product.Name}' has been deleted successfully.";
            }
            catch (System.Exception ex)
            {
                logger.LogError(ex, "Error deleting product {ProductId}", id);
                TempData["ErrorMessage"] = "An error occurred while deleting the product. Please try again.";
            }
            
            return RedirectToAction("Index");
        }

    }
}
