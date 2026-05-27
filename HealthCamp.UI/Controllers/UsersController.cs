using System.Security.Claims;
using HealthCamp.UI.Data;
using HealthCamp.UI.Models;
using HealthCamp.UI.Services;
using HealthCamp.UI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCamp.UI.Controllers;

[Authorize(Policy = "AdminOnly")]
public class UsersController(
    HealthCampDbContext context,
    IPasswordService passwordService,
    IApplicationLogService applicationLogService) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(await BuildIndexViewModelAsync());
    }

    public IActionResult Create()
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Password is required.");
        }
        else if (!passwordService.IsStrong(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Use 8+ chars with uppercase, lowercase, number and symbol.");
        }

        var userName = model.UserName.Trim();
        if (await context.Users.AnyAsync(user => user.UserName == userName))
        {
            ModelState.AddModelError(nameof(model.UserName), "Username already exists.");
        }

        if (!ModelState.IsValid)
        {
            await applicationLogService.LogAsync(
                "CreateUserValidationFailed",
                $"Create user request failed validation. Request: {RequestLogPayloadBuilder.Build(HttpContext)}",
                "Warning");
            TempData["ToastError"] = "Please fix the highlighted user details.";
            return View("Index", await BuildIndexViewModelAsync(createForm: model, activeModalId: "createUserModal"));
        }

        var user = new AppUser
        {
            FullName = model.FullName.Trim(),
            UserName = userName,
            PasswordHash = passwordService.Hash(model.Password!),
            Role = model.Role,
            IsActive = model.IsActive
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        await applicationLogService.LogAsync(
            "UserCreated",
            $"User created successfully. CreatedUserId: {user.Id}. Request: {RequestLogPayloadBuilder.Build(HttpContext)}",
            "Information");
        TempData["ToastSuccess"] = "User created successfully.";

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        return await context.Users.AnyAsync(user => user.Id == id)
            ? RedirectToAction(nameof(Index))
            : NotFound();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var user = await context.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(model.Password) && !passwordService.IsStrong(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Use 8+ chars with uppercase, lowercase, number and symbol.");
        }

        var userName = model.UserName.Trim();
        if (await context.Users.AnyAsync(existing => existing.Id != id && existing.UserName == userName))
        {
            ModelState.AddModelError(nameof(model.UserName), "Username already exists.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ToastError"] = "Please fix the highlighted user details.";
            return View("Index", await BuildIndexViewModelAsync(editForm: model, activeModalId: $"editUserModal{id}"));
        }

        var wasActive = user.IsActive;
        var passwordChanged = !string.IsNullOrWhiteSpace(model.Password);

        user.FullName = model.FullName.Trim();
        user.UserName = userName;
        user.Role = model.Role;
        user.IsActive = model.IsActive;
        if (passwordChanged)
        {
            user.PasswordHash = passwordService.Hash(model.Password!);
        }

        await context.SaveChangesAsync();
        TempData["ToastSuccess"] = "User updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (currentUserId == id.ToString())
        {
            TempData["ToastError"] = "You cannot delete your own account while signed in.";
            return RedirectToAction(nameof(Index));
        }

        var user = await context.Users.FindAsync(id);
        if (user is not null)
        {
            context.Users.Remove(user);
            await context.SaveChangesAsync();
            TempData["ToastSuccess"] = "User deleted successfully.";
        }
        else
        {
            TempData["ToastWarning"] = "User was not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<UserIndexViewModel> BuildIndexViewModelAsync( UserFormViewModel? createForm = null, UserFormViewModel? editForm = null, string? activeModalId = null)
    {
        var users = await context.Users
            .OrderBy(user => user.FullName)
            .AsNoTracking()
            .ToListAsync();

        return new UserIndexViewModel
        {
            Users = users,
            CreateForm = createForm ?? new UserFormViewModel(),
            EditForm = editForm,
            ActiveModalId = activeModalId
        };
    }
}
