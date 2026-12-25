using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    public class AccountController : Controller
    {
        public const string StampClaim = "Velsoir.SecurityStamp";

        // Checked when nobody has the email address, so that answer takes as long as a wrong password.
        private static readonly string NobodysPasswordHash =
            new PasswordHasher<User>().HashPassword(new User(), Guid.NewGuid().ToString());

        private const int TwoFactorCodeMinutes = 5;
        private const int MaxTwoFactorAttempts = 5;

        private const int MinimumRegisterSeconds = 3;
        private const int MaximumRegisterSeconds = 7200;
        private const string RegisterFormLoadedSessionKey = "Register_FormLoadedAt";

        private readonly VelsoirLeGoutContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IEmailService _emailService;
        private readonly ILogService _logService;
        private readonly ILoginAttemptService _loginAttemptService;
        private readonly AccountLinks _accountLinks;
        private readonly AccountEmails _accountEmails;
        private readonly IConfiguration _configuration;
        private readonly TimeProvider _clock;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            VelsoirLeGoutContext context,
            IPasswordHasher<User> passwordHasher,
            IEmailService emailService,
            ILogService logService,
            ILoginAttemptService loginAttemptService,
            AccountLinks accountLinks,
            AccountEmails accountEmails,
            IConfiguration configuration,
            TimeProvider clock,
            ILogger<AccountController> logger)
        {
            _logger = logger;
            _clock = clock;
            _context = context;
            _passwordHasher = passwordHasher;
            _emailService = emailService;
            _logService = logService;
            _loginAttemptService = loginAttemptService;
            _accountLinks = accountLinks;
            _accountEmails = accountEmails;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Register()
        {
            LoadRegisterRoles();
            SetRegisterFormLoadTime();

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            LoadRegisterRoles();

            string normalizedEmail = string.IsNullOrWhiteSpace(model.Email)
                ? "unknown"
                : model.Email.Trim().ToLowerInvariant();

            if (IsRobotSubmission(model))
            {
                await _logService.LogAsync(
                    "RegistrationBotBlocked",
                    $"Suspicious registration blocked. Email: {normalizedEmail}",
                    null,
                    normalizedEmail
                );

                ModelState.AddModelError("", "Registration could not be processed. Please try again.");

                model.Password = string.Empty;
                model.ConfirmPassword = string.Empty;
                model.Website = string.Empty;

                SetRegisterFormLoadTime();

                return View(model);
            }

            if (!ModelState.IsValid)
            {
                model.Password = string.Empty;
                model.ConfirmPassword = string.Empty;
                model.Website = string.Empty;

                return View(model);
            }

            bool roleIsAllowed = _context.Roles
                .Any(r => r.RoleId == model.RoleId && r.Name != "Admin");

            if (!roleIsAllowed)
            {
                await _logService.LogAsync(
                    "RegistrationBlocked",
                    $"Registration blocked because an invalid or admin role was submitted. Email: {normalizedEmail}",
                    null,
                    normalizedEmail
                );

                ModelState.AddModelError("", "Invalid role selected.");

                model.Password = string.Empty;
                model.ConfirmPassword = string.Empty;
                model.Website = string.Empty;

                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName.Trim(),
                Email = normalizedEmail,
                Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                RoleId = model.RoleId,
                CreatedAt = _clock.GetUtcNow().UtcDateTime,
                IsActive = true
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleId == model.RoleId);

            // Same answer whether or not the address is taken. Only its owner learns more, by email.
            TempData["SuccessMessage"] = "Check your email. We sent you a link to finish your registration." +
                (role?.Name == "Caterer" ? " Customers will see your kitchen once an admin approves it." : "");

            var existing = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (existing != null)
            {
                HttpContext.Session.Remove(RegisterFormLoadedSessionKey);

                if (existing.IsActive)
                {
                    _accountEmails.SendLimited(
                        existing.Email,
                        "You already have a Velsoir Le Goût account",
                        "Someone used this address to register, but you already have an account.\n\n" +
                        "You can sign in as usual. If you don't know the password, choose a new one here within one hour:\n" +
                        $"{_accountLinks.Create(AccountLink.ResetPassword, existing)}\n\n" +
                        "If this wasn't you, you can ignore this email.",
                        GetClientIpAddress());
                }

                return RedirectToAction("Login");
            }

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            if (role != null && role.Name == "Caterer")
            {
                _context.CatererProfiles.Add(new CatererProfile
                {
                    UserId = user.UserId,
                    BrandName = user.FullName,
                    Description = "New catering partner",
                    IsApproved = false
                });

                await _context.SaveChangesAsync();
            }

            HttpContext.Session.Remove(RegisterFormLoadedSessionKey);

            await _logService.LogAsync(
                "RegistrationSuccess",
                $"New {role?.Name ?? "Unknown"} account registered.",
                user.UserId,
                user.Email
            );

            SendConfirmation(user);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login(int? menu = null)
        {
            // Only a package id can cross sign-in, never a user-supplied redirect URL.
            if (menu is > 0) HttpContext.Session.SetInt32("SelectedMenu", menu.Value);
            else HttpContext.Session.Remove("SelectedMenu");

            bool twoFactorEnabled = IsTwoFactorEnabled();

            if (!twoFactorEnabled)
            {
                Clear2FA();
            }

            ViewBag.TwoFactorEnabled = twoFactorEnabled;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            string ipAddress = GetClientIpAddress();
            bool twoFactorEnabled = IsTwoFactorEnabled();
            ViewBag.TwoFactorEnabled = twoFactorEnabled;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string normalizedEmail = model.Email.Trim().ToLowerInvariant();

            if (_loginAttemptService.IsLocked(normalizedEmail, ipAddress, out string lockReason, out TimeSpan remaining))
            {
                await _logService.LogAsync(
                    "LoginBlockedRateLimit",
                    $"{lockReason} Remaining lockout: {Math.Ceiling(remaining.TotalMinutes)} minute(s). IP: {ipAddress}",
                    null,
                    normalizedEmail
                );

                ModelState.AddModelError(
                    "",
                    $"Too many failed login attempts. Please try again in {Math.Ceiling(remaining.TotalMinutes)} minute(s)."
                );

                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail && u.IsActive);

            if (user == null)
            {
                _passwordHasher.VerifyHashedPassword(new User(), NobodysPasswordHash, model.Password);
            }

            if (user == null || !VerifyPassword(user, model.Password))
            {
                int failedAttempts = _loginAttemptService.RecordFailedAttempt(
                    normalizedEmail,
                    ipAddress,
                    out bool isNowLocked,
                    out string reason,
                    out TimeSpan remainingTime
                );

                await _logService.LogAsync(
                    isNowLocked ? "LoginLockedAfterFailures" : "LoginFailed",
                    isNowLocked
                        ? $"{reason} Failed attempts: {failedAttempts}. IP: {ipAddress}"
                        : $"Invalid login attempt. Failed attempts: {failedAttempts}. IP: {ipAddress}",
                    user?.UserId,
                    normalizedEmail
                );

                if (isNowLocked)
                {
                    ModelState.AddModelError(
                        "",
                        $"Too many failed login attempts. Please try again in {Math.Ceiling(remainingTime.TotalMinutes)} minute(s)."
                    );
                }
                else
                {
                    ModelState.AddModelError("", "Invalid email or password.");
                }

                return View(model);
            }

            _loginAttemptService.ResetAttempts(normalizedEmail, ipAddress);

            if (!user.EmailConfirmed)
            {
                SendConfirmation(user);
                ModelState.AddModelError("", "Please confirm your email first. Use the link we sent you, and check your spam folder too.");
                return View(model);
            }

            if (!twoFactorEnabled)
            {
                Clear2FA();

                await SignInUserAsync(user);

                await _logService.LogAsync(
                    "LoginSuccess",
                    "User logged in successfully. Two-factor authentication was disabled from configuration.",
                    user.UserId,
                    user.Email
                );

                return RedirectByRole(user);
            }

            string code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            string expires = _clock.GetUtcNow().AddMinutes(TwoFactorCodeMinutes).ToString("O");

            HttpContext.Session.SetString("2FA_UserId", user.UserId.ToString());
            HttpContext.Session.SetString("2FA_Stamp", user.SecurityStamp.ToString());
            HttpContext.Session.SetString("2FA_Code", code);
            HttpContext.Session.SetString("2FA_Expires", expires);
            HttpContext.Session.SetInt32("2FA_Attempts", 0);
            HttpContext.Session.SetString("2FA_Message", $"A verification code was sent to {MaskEmail(user.Email)}.");

            try
            {
                await _emailService.SendAsync(
                    user.Email,
                    "Velsoir Le Gout Verification Code",
                    $"Your Velsoir Le Gout verification code is: {code}\n\nThis code expires in {TwoFactorCodeMinutes} minutes."
                );

                await _logService.LogAsync(
                    "TwoFactorCodeSent",
                    "Two-factor authentication code sent successfully.",
                    user.UserId,
                    user.Email
                );
            }
            catch (Exception ex)
            {
                Clear2FA();
                _logger.LogError(ex, "Could not send the sign-in code to user {UserId}", user.UserId);

                await _logService.LogAsync(
                    "TwoFactorEmailFailed",
                    $"Two-factor email failed. Error: {ex.Message}",
                    user.UserId,
                    user.Email
                );

                ModelState.AddModelError("", "We could not send the verification code. Please try again later.");
                return View(model);
            }

            return RedirectToAction("VerifyTwoFactor");
        }

        [HttpGet]
        public IActionResult VerifyTwoFactor()
        {
            if (!IsTwoFactorEnabled())
            {
                Clear2FA();
                return RedirectToAction("Login");
            }

            if (HttpContext.Session.GetString("2FA_UserId") == null)
            {
                return RedirectToAction("Login");
            }

            return View(new VerifyTwoFactorViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyTwoFactor(VerifyTwoFactorViewModel model)
        {
            if (!IsTwoFactorEnabled())
            {
                Clear2FA();
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string? code = HttpContext.Session.GetString("2FA_Code");
            string? userId = HttpContext.Session.GetString("2FA_UserId");
            string? expiresRaw = HttpContext.Session.GetString("2FA_Expires");
            int attempts = HttpContext.Session.GetInt32("2FA_Attempts") ?? 0;

            if (code == null || userId == null || expiresRaw == null)
            {
                ModelState.AddModelError("", "Session expired.");
                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserId == int.Parse(userId));

            if (user == null || !user.IsActive || user.SecurityStamp.ToString() != HttpContext.Session.GetString("2FA_Stamp"))
            {
                Clear2FA();
                ModelState.AddModelError("", "Session expired.");
                return View(model);
            }

            if (_clock.GetUtcNow() > DateTimeOffset.Parse(expiresRaw, CultureInfo.InvariantCulture))
            {
                await _logService.LogAsync(
                    "TwoFactorExpired",
                    "Two-factor authentication code expired.",
                    user.UserId,
                    user.Email
                );

                Clear2FA();
                ModelState.AddModelError("", "Code expired.");
                return View(model);
            }

            if (attempts >= MaxTwoFactorAttempts)
            {
                await _logService.LogAsync(
                    "TwoFactorLocked",
                    "Too many incorrect two-factor authentication attempts.",
                    user.UserId,
                    user.Email
                );

                Clear2FA();
                ModelState.AddModelError("", "Too many incorrect attempts. Please login again.");
                return View(model);
            }

            if (model.Code.Trim() != code)
            {
                attempts++;
                HttpContext.Session.SetInt32("2FA_Attempts", attempts);

                await _logService.LogAsync(
                    "TwoFactorFailed",
                    $"Incorrect two-factor authentication attempt {attempts}/{MaxTwoFactorAttempts}.",
                    user.UserId,
                    user.Email
                );

                ModelState.AddModelError("", "Wrong code.");
                return View(model);
            }

            await SignInUserAsync(user);

            await _logService.LogAsync(
                "LoginSuccess",
                "User logged in successfully after two-factor authentication.",
                user.UserId,
                user.Email
            );

            Clear2FA();

            return RedirectByRole(user);
        }

        /// <summary>Only shows a button, because mail scanners open every link.</summary>
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? token)
        {
            ViewBag.Token = await _accountLinks.FindUserAsync(AccountLink.ConfirmEmail, token) == null ? null : token;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmailPost(string? token)
        {
            var user = await _accountLinks.FindUserAsync(AccountLink.ConfirmEmail, token);

            if (user == null)
            {
                return View("ConfirmEmail");
            }

            user.EmailConfirmed = true;
            await _context.SaveChangesAsync();
            await _logService.LogAsync("EmailConfirmed", "Email address confirmed.", user.UserId, user.Email);

            TempData["SuccessMessage"] = "Your email is confirmed. You can sign in now.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string normalizedEmail = model.Email.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail && u.IsActive);

            if (user != null)
            {
                _accountEmails.SendLimited(
                    user.Email,
                    "Choose a new Velsoir Le Goût password",
                    "Someone asked for a new password for your account. Choose one here within one hour:\n" +
                    $"{_accountLinks.Create(AccountLink.ResetPassword, user)}\n\n" +
                    "If this wasn't you, you can ignore this email. Your password stays the same.",
                    GetClientIpAddress());

                await _logService.LogAsync("PasswordResetRequested", "Password reset requested.", user.UserId, user.Email);
            }

            ViewBag.Sent = true;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? token)
        {
            ViewBag.LinkIsDead = await _accountLinks.FindUserAsync(AccountLink.ResetPassword, token) == null;
            return View(new ResetPasswordViewModel { Token = token });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            var user = await _accountLinks.FindUserAsync(AccountLink.ResetPassword, model.Token);

            if (user != null && !ModelState.IsValid)
            {
                return View(model);
            }

            if (user == null || !await ChangePasswordAsync(user, model.Password))
            {
                ViewBag.LinkIsDead = true;
                return View(model);
            }

            _loginAttemptService.ResetAttempts(user.Email, GetClientIpAddress());
            await HttpContext.SignOutAsync();
            Clear2FA();

            _accountEmails.Send(
                user.Email,
                "Your Velsoir Le Goût password was changed",
                "Your password was changed and every device was signed out.\n\n" +
                "If this wasn't you, use \"Forgot your password?\" on the login page right away.");

            await _logService.LogAsync("PasswordReset", "Password changed with an emailed link.", user.UserId, user.Email);

            TempData["SuccessMessage"] = "Your password is changed. Please sign in.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            string? email = User.FindFirst(ClaimTypes.Email)?.Value;
            string? userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int? userId = int.TryParse(userIdValue, out int parsedUserId) ? parsedUserId : null;

            await HttpContext.SignOutAsync();
            Clear2FA();

            await _logService.LogAsync(
                "Logout",
                "User logged out.",
                userId,
                email
            );

            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        /// <summary>Whoever has the link reads the mailbox, so this confirms the address too.</summary>
        /// <returns>False when the same link was used a moment earlier.</returns>
        private async Task<bool> ChangePasswordAsync(User user, string password)
        {
            string hash = _passwordHasher.HashPassword(user, password);
            Guid newStamp = Guid.NewGuid();

            return await _context.Users
                .Where(u => u.UserId == user.UserId && u.SecurityStamp == user.SecurityStamp)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.PasswordHash, hash)
                    .SetProperty(u => u.SecurityStamp, newStamp)
                    .SetProperty(u => u.EmailConfirmed, true)) == 1;
        }

        private void SendConfirmation(User user)
        {
            _accountEmails.SendLimited(
                user.Email,
                "Confirm your Velsoir Le Goût account",
                "Welcome! Confirm your email within 24 hours to start using your account:\n" +
                $"{_accountLinks.Create(AccountLink.ConfirmEmail, user)}\n\n" +
                "If you didn't register, don't open the link.",
                GetClientIpAddress());
        }

        private bool IsTwoFactorEnabled()
        {
            string? value = _configuration["Security:EnableTwoFactor"];

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        private async Task SignInUserAsync(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.Name),
                new Claim(StampClaim, user.SecurityStamp.ToString())
            };

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = _clock.GetUtcNow().AddHours(8),
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                authProperties
            );
        }

        private IActionResult RedirectByRole(User user)
        {
            int? menu = HttpContext.Session.GetInt32("SelectedMenu");
            HttpContext.Session.Remove("SelectedMenu");
            if (user.Role.Name == "User" && menu.HasValue)
                return RedirectToAction("Details", "Menu", new { id = menu.Value });

            if (user.Role.Name == "Admin")
            {
                return RedirectToAction("Index", "Admin");
            }

            if (user.Role.Name == "Caterer")
            {
                return RedirectToAction("Dashboard", "Caterer");
            }

            return RedirectToAction("Index", "Home");
        }

        private void LoadRegisterRoles()
        {
            ViewBag.Roles = _context.Roles
                .Where(r => r.Name != "Admin")
                .ToList();
        }

        private void SetRegisterFormLoadTime()
        {
            HttpContext.Session.SetString(
                RegisterFormLoadedSessionKey,
                _clock.GetUtcNow().ToUnixTimeSeconds().ToString()
            );
        }

        private bool IsRobotSubmission(RegisterViewModel model)
        {
            if (!string.IsNullOrWhiteSpace(model.Website))
            {
                return true;
            }

            string? loadedAtRaw = HttpContext.Session.GetString(RegisterFormLoadedSessionKey);

            if (string.IsNullOrWhiteSpace(loadedAtRaw))
            {
                return true;
            }

            if (!long.TryParse(loadedAtRaw, out long loadedAt))
            {
                return true;
            }

            long now = _clock.GetUtcNow().ToUnixTimeSeconds();
            long elapsed = now - loadedAt;

            if (elapsed < MinimumRegisterSeconds)
            {
                return true;
            }

            if (elapsed > MaximumRegisterSeconds)
            {
                return true;
            }

            return false;
        }

        private void Clear2FA()
        {
            HttpContext.Session.Remove("2FA_UserId");
            HttpContext.Session.Remove("2FA_Stamp");
            HttpContext.Session.Remove("2FA_Code");
            HttpContext.Session.Remove("2FA_Expires");
            HttpContext.Session.Remove("2FA_Attempts");
            HttpContext.Session.Remove("2FA_Message");
        }

        private bool VerifyPassword(User user, string password)
        {
            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

            if (result == PasswordVerificationResult.Success)
            {
                return true;
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                _context.SaveChanges();
                return true;
            }

            return false;
        }

        private string GetClientIpAddress()
        {
            return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }

        private static string MaskEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            {
                return "your email address";
            }

            string[] parts = email.Split('@');
            string name = parts[0];
            string domain = parts[1];

            if (string.IsNullOrWhiteSpace(name))
            {
                return $"***@{domain}";
            }

            if (name.Length == 1)
            {
                return $"{name[0]}***@{domain}";
            }

            return $"{name[0]}***{name[^1]}@{domain}";
        }
    }
}
