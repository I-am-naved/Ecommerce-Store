using Microsoft.AspNetCore.Mvc;

namespace finalproject.Controllers
{
    public class ConsentController : Controller
    {
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Accept()
        {
            // Store consent in session instead of cookie
            HttpContext.Session.SetString("CookieConsent", "Accepted");
            return Ok(new { accepted = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Revoke()
        {
            // Remove consent from session
            HttpContext.Session.Remove("CookieConsent");
            return Ok(new { accepted = false });
        }
    }
}


