using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shelved.Web.Models.Entities;
using Shelved.Web.Models.ViewModels;

namespace Shelved.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ILogger<AccountController> _logger;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, ILogger<AccountController> logger)
    {
        _users = users;
        _signIn = signIn;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            DisplayName = model.DisplayName.Trim(),
        };

        var result = await _users.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        _logger.LogInformation("New account {UserName}", user.UserName);
        await _signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = $"Welcome to Shelved, {user.DisplayName}!";
        return RedirectToAction("Index", "Books");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = model.UserNameOrEmail.Contains('@')
            ? await _users.FindByEmailAsync(model.UserNameOrEmail.Trim())
            : await _users.FindByNameAsync(model.UserNameOrEmail.Trim());

        if (user is not null)
        {
            var result = await _signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                _logger.LogInformation("{UserName} signed in", user.UserName);
                // Url.IsLocalUrl prevents open-redirect attacks via ?returnUrl=https://evil.example
                return Url.IsLocalUrl(model.ReturnUrl) ? Redirect(model.ReturnUrl) : RedirectToAction("Index", "Books");
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning("{UserName} locked out", user.UserName);
                ModelState.AddModelError(string.Empty, "Too many failed attempts. Try again in a few minutes.");
                return View(model);
            }
        }

        // Same message whether the user exists or not, so accounts can't be enumerated.
        ModelState.AddModelError(string.Empty, "Invalid username/email or password.");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => RedirectToAction("Status", "Home", new { code = 403 });
}
