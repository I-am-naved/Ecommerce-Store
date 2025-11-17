using finalproject.Models;
using finalproject.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace finalproject.Controllers
{
    public class ShoppingController : Controller
    {
        private readonly ApplicationDBContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<ShoppingController> _logger;

        public ShoppingController(ApplicationDBContext context, IEmailService emailService, ILogger<ShoppingController> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        public IActionResult Index(bool? fromAdmin = false, string? q = null, string? categoory = null)
        {
            // Set session if coming from admin page
            if (fromAdmin == true)
            {
                HttpContext.Session.SetString("FromAdmin", "true");
            }
            
            var products = _context.Products.AsQueryable();
            
            // Search by product name
            if (!string.IsNullOrWhiteSpace(q))
            {
                products = products.Where(p => p.Name.Contains(q) || p.Brand.Contains(q) || (p.Description != null && p.Description.Contains(q)));
            }
            
            // Filter by category
            if (!string.IsNullOrWhiteSpace(categoory))
            {
                products = products.Where(p => p.Categoory == categoory);
            }
            
            // Order: if search query exists, prioritize products that start with the query (product name first)
            var productList = products.ToList();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var searchTerm = q.ToLower().Trim();
                productList = productList
                    // First: Products where name starts with search term (highest priority)
                    .OrderByDescending(p => p.Name.ToLower().StartsWith(searchTerm))
                    // Second: Products where name contains search term
                    .ThenByDescending(p => p.Name.ToLower().Contains(searchTerm))
                    // Third: Products where brand starts with search term
                    .ThenByDescending(p => p.Brand.ToLower().StartsWith(searchTerm))
                    // Fourth: Products where brand contains search term
                    .ThenByDescending(p => p.Brand.ToLower().Contains(searchTerm))
                    // Fifth: Products where description contains search term
                    .ThenByDescending(p => p.Description != null && p.Description.ToLower().Contains(searchTerm))
                    // Finally: Order by creation date (newest first)
                    .ThenByDescending(p => p.CreatedAt)
                    .ToList();
            }
            else
            {
                productList = productList.OrderByDescending(p => p.CreatedAt).ToList();
            }
            
            return View(productList);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearAdminSession()
        {
            HttpContext.Session.Remove("FromAdmin");
            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddToCart(int productId, int quantity = 1)
        {
            var product = _context.Products.Find(productId);
            if (product == null)
            {
                return NotFound();
            }

            var cart = GetCart();
            var existingItem = cart.FirstOrDefault(x => x.ProductId == productId);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItemViewModel
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Brand = product.Brand,
                    ImageFileName = product.ImageFileName,
                    Price = product.Price,
                    Quantity = quantity
                });
            }

            SaveCart(cart);
            return RedirectToAction("Index");
        }

        public IActionResult Cart()
        {
            var cart = GetCart();
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateCart(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.ProductId == productId);

            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    item.Quantity = quantity;
                }
                SaveCart(cart);
            }

            return RedirectToAction("Cart");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.ProductId == productId);
            if (item != null)
            {
                cart.Remove(item);
                SaveCart(cart);
            }

            return RedirectToAction("Cart");
        }

        public IActionResult Checkout()
        {
            var cart = GetCart();
            if (cart.Count == 0)
            {
                return RedirectToAction("Cart");
            }

            var subtotal = cart.Sum(x => x.Subtotal);
            var gstRate = 0.05m; // 5% GST
            var gstAmount = Math.Round(subtotal * gstRate, 2, MidpointRounding.AwayFromZero);
            var deliveryCharge = 7.99m;
            var grandTotal = subtotal + gstAmount + deliveryCharge;

            var checkoutViewModel = new CheckoutViewModel
            {
                CartItems = cart,
                Subtotal = subtotal,
                GstAmount = gstAmount,
                DeliveryCharge = deliveryCharge,
                TotalAmount = grandTotal
            };

            // Pre-fill user information if logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId != null)
            {
                var user = _context.Users.Find(userId);
                if (user != null)
                {
                    checkoutViewModel.CustomerName = user.FullName;
                    checkoutViewModel.Email = user.Email;
                    checkoutViewModel.Phone = user.Phone;
                    checkoutViewModel.Address = user.Address;
                }
            }

            return View(checkoutViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var cart = GetCart();
            if (cart.Count == 0)
            {
                return RedirectToAction("Cart");
            }

            model.CartItems = cart;
            var subtotal = cart.Sum(x => x.Subtotal);
            var gstRate = 0.05m; // 5% GST
            var gstAmount = Math.Round(subtotal * gstRate, 2, MidpointRounding.AwayFromZero);
            var deliveryCharge = 7.99m;
            var grandTotal = subtotal + gstAmount + deliveryCharge;

            model.Subtotal = subtotal;
            model.GstAmount = gstAmount;
            model.DeliveryCharge = deliveryCharge;
            model.TotalAmount = grandTotal;

            // Validate card fields only if payment method is not PayPal
            if (model.PaymentMethod != "PayPal")
            {
                if (string.IsNullOrWhiteSpace(model.CardHolderName))
                {
                    ModelState.AddModelError(nameof(model.CardHolderName), "Card holder name is required.");
                }
                
                // Validate card number (accept any format with digits)
                if (string.IsNullOrWhiteSpace(model.CardNumber))
                {
                    ModelState.AddModelError(nameof(model.CardNumber), "Card number is required.");
                }
                else
                {
                    // Remove spaces and dashes, check if it has at least 13 digits (minimum for valid cards)
                    var cardDigits = new string(model.CardNumber.Where(char.IsDigit).ToArray());
                    if (cardDigits.Length < 13 || cardDigits.Length > 19)
                    {
                        ModelState.AddModelError(nameof(model.CardNumber), "Card number must be between 13 and 19 digits.");
                    }
                }
                
                // Validate expiry date format (MM/YY)
                if (string.IsNullOrWhiteSpace(model.CardExpiry))
                {
                    ModelState.AddModelError(nameof(model.CardExpiry), "Card expiry date is required.");
                }
                else
                {
                    // Check format MM/YY
                    if (!System.Text.RegularExpressions.Regex.IsMatch(model.CardExpiry, @"^(0[1-9]|1[0-2])\/([0-9]{2})$"))
                    {
                        ModelState.AddModelError(nameof(model.CardExpiry), "Please enter expiry date in MM/YY format (e.g., 04/29).");
                    }
                }
                
                // Validate CVV (3-4 digits)
                if (string.IsNullOrWhiteSpace(model.CardCVV))
                {
                    ModelState.AddModelError(nameof(model.CardCVV), "CVV is required.");
                }
                else
                {
                    var cvvDigits = new string(model.CardCVV.Where(char.IsDigit).ToArray());
                    if (cvvDigits.Length < 3 || cvvDigits.Length > 4)
                    {
                        ModelState.AddModelError(nameof(model.CardCVV), "CVV must be 3 or 4 digits.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Extract last 4 digits of card number for storage (if provided)
            var cardLastFour = "";
            var cardHolderName = "";
            if (model.PaymentMethod != "PayPal" && !string.IsNullOrWhiteSpace(model.CardNumber))
            {
                var cardNumberDigits = new string(model.CardNumber.Where(char.IsDigit).ToArray());
                cardLastFour = cardNumberDigits.Length >= 4 
                    ? cardNumberDigits.Substring(cardNumberDigits.Length - 4) 
                    : cardNumberDigits;
                cardHolderName = model.CardHolderName;
            }

            // Get user ID from session if logged in
            var userId = HttpContext.Session.GetInt32("UserId");

            // Create order with payment information
            var order = new Order
            {
                CustomerName = model.CustomerName,
                Email = model.Email,
                Address = model.Address,
                Phone = model.Phone,
                TotalAmount = grandTotal,
                PaymentMethod = model.PaymentMethod,
                CardHolderName = cardHolderName,
                CardLastFour = cardLastFour,
                UserId = userId,
                CreatedAt = DateTime.Now
            };

            _context.Orders.Add(order);
            _context.SaveChanges();

            // Create order items
            foreach (var cartItem in cart)
            {
                var orderItem = new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = cartItem.ProductId,
                    Quantity = cartItem.Quantity,
                    Price = cartItem.Price
                };
                _context.OrderItems.Add(orderItem);
            }

            _context.SaveChanges();

            // Reload order with all relationships for email
            var orderForEmail = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefault(o => o.Id == order.Id);

            // Send confirmation email
            if (orderForEmail != null)
            {
                try
                {
                    await _emailService.SendOrderConfirmationEmailAsync(model.Email, model.CustomerName, orderForEmail);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send confirmation email");
                    // Continue even if email fails
                }
            }

            // Clear cart
            ClearCart();

            return RedirectToAction("OrderConfirmation", new { orderId = order.Id });
        }

        public IActionResult OrderConfirmation(int orderId)
        {
            var order = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefault(o => o.Id == orderId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cart = GetCart();
            return Json(new { count = cart.Sum(x => x.Quantity) });
        }

        private List<CartItemViewModel> GetCart()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
            {
                return new List<CartItemViewModel>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<CartItemViewModel>>(cartJson) ?? new List<CartItemViewModel>();
            }
            catch
            {
                return new List<CartItemViewModel>();
            }
        }

        private void SaveCart(List<CartItemViewModel> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("Cart", cartJson);
        }

        private void ClearCart()
        {
            HttpContext.Session.Remove("Cart");
        }
    }
}

