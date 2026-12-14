using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

[AutoValidateAntiforgeryToken]
public class AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn,
    Day6_Nông_Văn_NguyênContext db) : Controller
{
    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register([EmailAddress] string email, string password, string confirmPassword)
    {
        if (password != confirmPassword)
            ModelState.AddModelError("", "Mật khẩu xác nhận không khớp.");
        if (!ModelState.IsValid) return View();

        var user = new IdentityUser(email) { Email = email };
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, "User");
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            return View();
        }

        await transaction.CommitAsync();
        await signIn.SignInAsync(user, false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl) => View(model: returnUrl);

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password, bool rememberMe, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(model: returnUrl);
        var result = await signIn.PasswordSignInAsync(email, password, rememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Đăng nhập thất bại. Hãy kiểm tra email và mật khẩu hoặc thử lại sau.");
            return View(model: returnUrl);
        }
        if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
