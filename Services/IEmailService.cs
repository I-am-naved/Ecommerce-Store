namespace finalproject.Services
{
    public interface IEmailService
    {
        Task SendOrderConfirmationEmailAsync(string toEmail, string customerName, Models.Order order);
        Task SendOrderDelayUpdateEmailAsync(string toEmail, string customerName, Models.Order order, string? note = null);
    }
}

