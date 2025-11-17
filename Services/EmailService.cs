using System.Net;
using System.Net.Mail;
using finalproject.Models;

namespace finalproject.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendOrderConfirmationEmailAsync(string toEmail, string customerName, Order order)
        {
            try
            {
                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUser = _configuration["EmailSettings:SmtpUser"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? smtpUser ?? "noreply@store.com";

                if (string.IsNullOrEmpty(smtpUser) || string.IsNullOrEmpty(smtpPassword))
                {
                    _logger.LogWarning("Email settings not configured. Skipping email send.");
                    return;
                }

                if (string.IsNullOrEmpty(fromEmail))
                {
                    fromEmail = smtpUser ?? "noreply@store.com";
                }

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(smtpUser, smtpPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, "E-Commerce Store"),
                        Subject = $"Order Confirmation - Payment Received - Order #{order.Id}",
                        Body = GenerateOrderConfirmationEmailBody(customerName, order),
                        IsBodyHtml = true
                    };

                    mailMessage.To.Add(toEmail);

                    await client.SendMailAsync(mailMessage);
                    _logger.LogInformation($"Order confirmation email sent to {toEmail}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending order confirmation email");
                // Don't throw - email failure shouldn't break the order process
            }
        }

        public async Task SendOrderDelayUpdateEmailAsync(string toEmail, string customerName, Order order, string? note = null)
        {
            try
            {
                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUser = _configuration["EmailSettings:SmtpUser"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? smtpUser ?? "noreply@store.com";

                if (string.IsNullOrEmpty(smtpUser) || string.IsNullOrEmpty(smtpPassword))
                {
                    _logger.LogWarning("Email settings not configured. Skipping email send.");
                    return;
                }

                if (string.IsNullOrEmpty(fromEmail))
                {
                    fromEmail = smtpUser ?? "noreply@store.com";
                }

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(smtpUser, smtpPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, "E-Commerce Store"),
                        Subject = $"Order Update - Delay Notice for Order #{order.Id}",
                        Body = GenerateOrderDelayEmailBody(customerName, order, note),
                        IsBodyHtml = true
                    };

                    mailMessage.To.Add(toEmail);

                    await client.SendMailAsync(mailMessage);
                    _logger.LogInformation($"Order delay update email sent to {toEmail}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending order delay update email");
            }
        }

        private string GenerateOrderConfirmationEmailBody(string customerName, Order order)
        {
            var itemsHtml = string.Join("", order.OrderItems.Select(item =>
                $@"
                <tr>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd;'>{item.Product.Name}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: center;'>{item.Quantity}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: right;'>${item.Price:F2}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: right;'>${item.Subtotal:F2}</td>
                </tr>"
            ));

            // Build payment info HTML
            var paymentInfoHtml = $"<p><strong>Payment Method:</strong> {order.PaymentMethod}</p>";
            if (!string.IsNullOrWhiteSpace(order.CardHolderName))
            {
                paymentInfoHtml += $"<p><strong>Card Holder:</strong> {order.CardHolderName}</p>";
                paymentInfoHtml += $"<p><strong>Card Number:</strong> **** **** **** {order.CardLastFour}</p>";
            }

            return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #4CAF50; color: white; padding: 20px; text-align: center; }}
                    .content {{ padding: 20px; background-color: #f9f9f9; }}
                    table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
                    th {{ background-color: #4CAF50; color: white; padding: 10px; text-align: left; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>Order Confirmation</h1>
                    </div>
                    <div class='content'>
                        <p>Dear {customerName},</p>
                        <p>Thank you for your purchase! Your order has been confirmed.</p>
                        <p><strong>Order Number:</strong> #{order.Id}</p>
                        <p><strong>Order Date:</strong> {order.CreatedAt:MMMM dd, yyyy HH:mm}</p>
                        <p><strong>Shipping Address:</strong> {order.Address}</p>
                        <p><strong>Phone:</strong> {order.Phone}</p>
                        <h3>Payment Information:</h3>
                        {paymentInfoHtml}
                        <p style='color: green; font-weight: bold;'>✓ Payment Confirmed</p>
                        <h3>Order Items:</h3>
                        <table>
                            <thead>
                                <tr>
                                    <th>Product</th>
                                    <th>Quantity</th>
                                    <th>Price</th>
                                    <th>Subtotal</th>
                                </tr>
                            </thead>
                            <tbody>
                                {itemsHtml}
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan='3' style='text-align: right; padding: 10px;'><strong>Total:</strong></td>
                                    <td style='text-align: right; padding: 10px;'><strong>${order.TotalAmount:F2}</strong></td>
                                </tr>
                            </tfoot>
                        </table>
                        <p>We will process your order and send you another email when it ships.</p>
                        <p>Thank you for shopping with us!</p>
                    </div>
                </div>
            </body>
            </html>";
        }

        private string GenerateOrderDelayEmailBody(string customerName, Order order, string? note)
        {
            var message = string.IsNullOrWhiteSpace(note)
                ? "We’re sorry, your order is taking a bit longer than expected. We’re actively working on it and will provide another update soon."
                : WebUtility.HtmlEncode(note);

            return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #f59e0b; color: white; padding: 20px; text-align: center; }}
                    .content {{ padding: 20px; background-color: #f9f9f9; }}
                    .tag {{ display: inline-block; background: #fff3cd; color: #8a6d3b; border: 1px solid #ffeeba; padding: 4px 8px; border-radius: 4px; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>Order Update</h1>
                    </div>
                    <div class='content'>
                        <p>Dear {customerName},</p>
                        <p class='tag'>Order #{order.Id} placed on {order.CreatedAt:MMMM dd, yyyy HH:mm}</p>
                        <p>{message}</p>
                        <p><strong>Shipping Address:</strong> {order.Address}</p>
                        <p><strong>Phone:</strong> {order.Phone}</p>
                        <p>We sincerely appreciate your patience.</p>
                        <p>— E-Commerce Store Support</p>
                    </div>
                </div>
            </body>
            </html>";
        }
    }
}

