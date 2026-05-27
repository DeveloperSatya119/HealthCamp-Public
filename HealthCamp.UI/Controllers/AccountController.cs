using System.Security.Claims;
using HealthCamp.UI.Data;
using HealthCamp.UI.Models;
using HealthCamp.UI.Services;
using HealthCamp.UI.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCamp.UI.Controllers;

public class AccountController(
    HealthCampDbContext context,
    IPasswordService passwordService,
    IApplicationLogService applicationLogService) : Controller
{
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.IsInRole("Admin") || User.IsInRole("Viewer") || User.IsInRole("User")
                ? RedirectToAction("Index", "Dashboard")
                : RedirectToAction("Index", "Records");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl, RememberMe = true });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await applicationLogService.LogAsync(
                "LoginValidationFailed",
                $"Login validation failed. Request: {RequestLogPayloadBuilder.Build(HttpContext)}",
                "Warning");
            TempData["ToastError"] = "Please enter your login details.";
            return View(model);
        }

        var userName = model.UserName.Trim();
        var user = await context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(appUser =>
                appUser.IsActive
                && appUser.UserName == userName);
        if (user is null || !passwordService.Verify(model.Password, user.PasswordHash))
        {
            await applicationLogService.LogAsync(
                "LoginFailed",
                $"Invalid login attempt for username '{userName}'. Request: {RequestLogPayloadBuilder.Build(HttpContext)}",
                "Warning");
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            TempData["ToastError"] = "Invalid username or password.";
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("PasswordHash", user.PasswordHash)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var properties = new AuthenticationProperties
        {
            IsPersistent = model.RememberMe,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(model.RememberMe ? 24 : 8)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        await applicationLogService.LogAsync(
            "LoginSucceeded",
            $"User '{user.FullName}' ({user.UserName}) logged in successfully. RememberMe: {model.RememberMe}.",
            "Information");
        TempData["ToastSuccess"] = $"Welcome, {user.FullName}.";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return user.Role is UserRole.Admin or UserRole.Viewer or UserRole.User
            ? RedirectToAction("Index", "Dashboard")
            : RedirectToAction("Index", "Records");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["ToastInfo"] = "You have been logged out.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public async Task<IActionResult> AccessDenied()
    {
        TempData["ToastError"] = "You do not have permission to access this page.";
        return View();
    }
}
