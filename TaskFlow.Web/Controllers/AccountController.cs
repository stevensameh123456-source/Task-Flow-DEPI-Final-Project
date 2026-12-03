using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using TaskFlow.Data.Identity;
using TaskFlow.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace TaskFlow.Web.Controllers;

public class AccountController : AppController
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IPermissionService _permissions;
    private readonly UserOverviewService _overview;
    private readonly AppDbContext _db;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
                             IPermissionService permissions, UserOverviewService overview, AppDbContext db)
    {
        _users = users;
        _signIn = signIn;
        _permissions = permissions;
        _overview = overview;
        _db = db;
    }

    private async Task<bool> RegistrationEnabledAsync()
    {
        var value = await _db.SystemSettings.AsNoTracking().Where(x => x.Key == "AllowRegistrations").Select(x => x.Value).FirstOrDefaultAsync();
        return !bool.TryParse(value, out var enabled) || enabled;
    }

    // ------------------------------------------------------------------ login
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(string? email, string? password, string? rememberMe, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        var user = string.IsNullOrWhiteSpace(email) ? null : await _users.FindByEmailAsync(email.Trim());
        if (user == null || !user.IsActive || string.IsNullOrEmpty(password))
        {
            ViewBag.Error = "Invalid e-mail or password.";
            return View();
        }

        var result = await _signIn.PasswordSignInAsync(user, password, IsChecked(rememberMe), lockoutOnFailure: true);
        if (result.Succeeded)
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");

        ViewBag.Error = result.IsLockedOut ? "Too many attempts. Please try again in a few minutes." : "Invalid e-mail or password.";
        return View();
    }

    // ------------------------------------------------------------------ register
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        if (!await RegistrationEnabledAsync()) return View("RegistrationDisabled");
        return View();
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Register(string? fullName, string? email, string? password, string? confirmPassword, string? agreeTerms)
    {
        if (!await RegistrationEnabledAsync()) return View("RegistrationDisabled");
        string? error = null;
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 3 || fullName.Trim().Length > 100) error = "Full name must be between 3 and 100 characters.";
        else if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email.Trim())) error = "Please enter a valid e-mail address.";
        else if (string.IsNullOrEmpty(password)) error = "Password is required.";
        else if (password != confirmPassword) error = "Passwords do not match.";
        else if (!IsChecked(agreeTerms)) error = "You must accept the terms to create an account.";

        if (error != null)
        {
            ViewBag.Error = error;
            return View();
        }

        var user = new ApplicationUser
        {
            UserName = email!.Trim(),
            Email = email.Trim(),
            FullName = fullName!.Trim(),
            JobRole = JobRole.Employee
        };
        var result = await _users.CreateAsync(user, password!);
        if (!result.Succeeded)
        {
            ViewBag.Error = string.Join(" ", result.Errors.Select(e => e.Description));
            return View();
        }

        await _signIn.SignInAsync(user, isPersistent: false);
        Success($"Welcome to TaskFlow, {user.FullName.Split(' ')[0]}!");
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult AccessDenied() => View();

    // ------------------------------------------------------------------ profile
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetUserAsync(User) ?? throw new NotFoundException("Your account was not found.");
        var projects = await _overview.ProjectsWithTasksAsync(UserId);
        var mine = projects.SelectMany(p => p.Tasks).Where(t => t.AssigneeId == UserId).ToList();

        return View(new ProfileVM
        {
            FullName = user.FullName,
            Email = user.Email ?? "",
            JobRole = user.JobRole,
            CreatedAt = user.CreatedAt,
            Workspaces = (await _overview.WorkspacesAsync(UserId)).Count,
            Projects = projects.Count,
            AssignedTasks = mine.Count,
            DoneTasks = mine.Count(t => t.Status == WorkStatus.Done),
            JobRoles = _permissions.GetJobRoles()
        });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateProfile(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 3 || fullName.Trim().Length > 100)
            throw new BusinessRuleException("Full name must be between 3 and 100 characters.");
        var user = await _users.GetUserAsync(User) ?? throw new NotFoundException("Your account was not found.");
        user.FullName = fullName.Trim();
        // JobRole is an administrative assignment; users must not promote themselves from Profile.
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded) throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await _signIn.RefreshSignInAsync(user); // the new name / job role go into the cookie
        Success("Your profile was updated.");
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(string? currentPassword, string? newPassword, string? confirmPassword)
    {
        if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
            throw new BusinessRuleException("Enter your current password and the new one.");
        if (newPassword != confirmPassword) throw new BusinessRuleException("The new passwords do not match.");

        var user = await _users.GetUserAsync(User) ?? throw new NotFoundException("Your account was not found.");
        var result = await _users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded) throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await _signIn.RefreshSignInAsync(user);
        Success("Your password was changed.");
        return RedirectToAction(nameof(Profile));
    }
}
