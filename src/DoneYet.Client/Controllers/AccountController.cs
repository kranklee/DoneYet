using System.Net;
using System.Security.Claims;
using DoneYet.Client.Models;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Client.Controllers;

[AllowAnonymous]
[Route("account")]
public class AccountController(DoneYetApi api) : Controller
{
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? LocalRedirect("/") : View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost("login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);
        try
        {
            var auth = await api.LoginAsync(new LoginRequest(form.Email, form.Password));
            await SignInAsync(auth);
            return !string.IsNullOrEmpty(form.ReturnUrl) && Url.IsLocalUrl(form.ReturnUrl) ? LocalRedirect(form.ReturnUrl) : LocalRedirect("/");
        }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.Unauthorized)
        {
            ModelState.AddModelError(string.Empty, ex.IsGatewayFault
                ? $"The API gateway refused the request ({ex.Summary}). Check Api:ApiKey in the client settings."
                : "That email and password don't match an account.");
            return View(form);
        }
    }

    [HttpGet("register")]
    public IActionResult Register() => View(new RegisterForm());

    [HttpPost("register"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid) return View(form);
        try
        {
            var auth = await api.RegisterAsync(new RegisterRequest(form.FullName, form.Email, form.Password));
            await SignInAsync(auth);
            TempData["Flash"] = "Account created. Start by making a group for one of your courses.";
            return LocalRedirect("/groups");
        }
        catch (ApiException ex) when (ex.Status is HttpStatusCode.Conflict or HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(ex.Status == HttpStatusCode.Conflict ? nameof(form.Email) : string.Empty, ex.Summary);
            return View(form);
        }
    }

    [HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return LocalRedirect("/account/login");
    }

    private Task SignInAsync(AuthResponse auth)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, auth.User.Id.ToString()),
            new(ClaimTypes.Name, auth.User.FullName),
            new(ClaimTypes.Email, auth.User.Email),
            new(ClaimTypes.Role, auth.User.Role.ToString()),
            new(BearerTokenHandler.TokenClaim, auth.AccessToken)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

        // The cookie dies with the token, so the client never holds an expired JWT for long.
        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTime.SpecifyKind(auth.ExpiresAt, DateTimeKind.Utc) });
    }
}
