using finalproject.Models;
using finalproject.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace finalproject.Controllers;

public class AuthController : Controller
{
    private readonly ApplicationDBContext _context;
    private readonly IFirebaseAuthenticationService _firebaseAuth;
    private readonly AuthAbuseProtection _abuse;
    private readonly RecaptchaService _captcha;
    private readonly ILogger<AuthController> _logger;

    public AuthController(ApplicationDBContext context, IFirebaseAuthenticationService firebaseAuth, AuthAbuseProtection abuse, RecaptchaService captcha, ILogger<AuthController> logger)
    { _context = context; _firebaseAuth = firebaseAuth; _abuse = abuse; _captcha = captcha; _logger = logger; }

    [HttpGet] public IActionResult Register() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        if (!Begin("signup", model.Email, out var retry)) return TooMany(nameof(Register), retry);
        if (!await _captcha.VerifyAsync(model.RecaptchaToken, Ip(), ct)) { ModelState.AddModelError("", "Please complete the CAPTCHA challenge."); return View(model); }
        try
        {
            var result = await _firebaseAuth.RegisterAsync(model.Email.Trim(), model.Password, model.FullName.Trim(), ct);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email, ct);
            if (user is null)
            {
                user = new User { FirebaseUid = result.LocalId, FullName = model.FullName, Email = model.Email, Phone = model.Phone, Address = model.Address, Password = "FIREBASE_MANAGED" };
                _context.Users.Add(user);
            }
            else user.FirebaseUid = result.LocalId;
            await _context.SaveChangesAsync(ct);
            await _abuse.RecordSuccessAsync("signup", Ip(), model.Email, ct);
            SignIn(user); TempData["SuccessMessage"] = "Registration successful! Welcome to our store.";
            return RedirectToAction("Index", "Shopping");
        }
        catch (FirebaseAuthenticationException ex) { await _abuse.RecordFailureAsync("signup", Ip(), model.Email, ct); ModelState.AddModelError("", FriendlyError(ex.Message)); return View(model); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View(model); }
    }

    [HttpGet] public IActionResult Login() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        if (!Begin("login", model.Email, out var retry)) return TooMany(nameof(Login), retry);
        if (!await _captcha.VerifyAsync(model.RecaptchaToken, Ip(), ct)) { ModelState.AddModelError("", "Please complete the CAPTCHA challenge."); return View(model); }
        try
        {
            var result = await _firebaseAuth.LoginAsync(model.Email.Trim(), model.Password, ct);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.FirebaseUid == result.LocalId || u.Email == model.Email, ct);
            if (user is null) { ModelState.AddModelError("", "Your account profile is incomplete. Please register again."); return View(model); }
            user.FirebaseUid = result.LocalId; user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct); await _abuse.RecordSuccessAsync("login", Ip(), model.Email, ct);
            SignIn(user); TempData["SuccessMessage"] = $"Welcome back, {user.FullName}!";
            return RedirectToAction("Index", "Shopping");
        }
        catch (FirebaseAuthenticationException ex) { await _abuse.RecordFailureAsync("login", Ip(), model.Email, ct); ModelState.AddModelError("", FriendlyError(ex.Message)); return View(model); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View(model); }
    }

    [HttpGet] public IActionResult PasswordReset() => View(new PasswordResetViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PasswordReset(PasswordResetViewModel model, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(model.Email)) ModelState.AddModelError("Email", "Email is required.");
        if (!ModelState.IsValid) return View(model);
        if (!Begin("passwordreset", model.Email, out var retry)) return TooMany(nameof(PasswordReset), retry);
        if (!await _captcha.VerifyAsync(model.RecaptchaToken, Ip(), ct)) { ModelState.AddModelError("", "Please complete the CAPTCHA challenge."); return View(model); }
        try
        {
            await _firebaseAuth.SendPasswordResetAsync(model.Email.Trim(), ct);
            await _abuse.RecordSuccessAsync("passwordreset", Ip(), model.Email, ct);
            TempData["SuccessMessage"] = "If an account exists for that email, a password-reset message has been sent.";
            return RedirectToAction(nameof(Login));
        }
        catch (Exception ex) when (ex is FirebaseAuthenticationException or InvalidOperationException)
        { await _abuse.RecordFailureAsync("passwordreset", Ip(), model.Email, ct); _logger.LogWarning(ex, "Password reset failed"); ModelState.AddModelError("", "Password reset could not be started. Check your Firebase configuration."); return View(model); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Logout() { HttpContext.Session.Clear(); TempData["SuccessMessage"] = "You have been logged out successfully."; return RedirectToAction("Index", "Shopping"); }

    public IActionResult Profile()
    {
        var userId = HttpContext.Session.GetInt32("UserId"); if (userId == null) return RedirectToAction(nameof(Login));
        var user = _context.Users.Include(u => u.Orders).ThenInclude(o => o.OrderItems).ThenInclude(oi => oi.Product).FirstOrDefault(u => u.Id == userId);
        return user is null ? RedirectToAction(nameof(Login)) : View(user);
    }

    private bool Begin(string action, string? accountKey, out TimeSpan retry) => _abuse.TryBegin(action, Ip(), accountKey, out retry);
    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    private IActionResult TooMany(string view, TimeSpan retry) { Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retry.TotalSeconds)).ToString(); ModelState.AddModelError("", "Too many attempts. Please try again later."); return View(view); }
    private void SignIn(User user) { HttpContext.Session.SetInt32("UserId", user.Id); HttpContext.Session.SetString("UserName", user.FullName); HttpContext.Session.SetString("UserEmail", user.Email); HttpContext.Session.SetString("IsAdmin", user.IsAdmin.ToString()); }
    private static string FriendlyError(string code) => code switch { "EMAIL_EXISTS" => "This email is already registered.", "INVALID_LOGIN_CREDENTIALS" or "INVALID_PASSWORD" or "EMAIL_NOT_FOUND" => "Invalid email or password.", "WEAK_PASSWORD" => "Choose a stronger password.", _ => "The authentication request could not be completed." };
}
