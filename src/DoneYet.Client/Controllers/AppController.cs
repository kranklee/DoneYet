using System.Net;
using System.Security.Claims;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace DoneYet.Client.Controllers;

[Authorize]
public abstract class AppController : Controller
{
    protected int MyId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    protected bool IAmInstructor => User.IsInRole("Instructor");

    protected void Flash(string message, string kind = "ok")
    {
        TempData["Flash"] = message;
        TempData["FlashKind"] = kind;
    }

    protected void Stamped(string domId) => TempData["Stamped"] = domId;

    protected IActionResult BackTo(string? returnUrl, string fallback) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : LocalRedirect(fallback);

    protected void AddApiErrors(ApiException ex, object form, IDictionary<string, string>? rename = null)
    {
        var props = form.GetType().GetProperties().Select(p => p.Name).ToList();
        if (ex.Errors.Count == 0)
        {
            ModelState.AddModelError(string.Empty, ex.Summary);
            return;
        }

        foreach (var (rawKey, messages) in ex.Errors)
        {
            var key = rawKey.TrimStart('$', '.');
            if (rename is not null && rename.TryGetValue(key.ToLowerInvariant(), out var renamed)) key = renamed;
            var match = props.FirstOrDefault(p => string.Equals(p, key, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
            foreach (var message in messages) ModelState.AddModelError(match, message);
        }
    }
}

public class ApiExceptionFilter(ITempDataDictionaryFactory tempDataFactory) : IAsyncExceptionFilter
{
    public async Task OnExceptionAsync(ExceptionContext context)
    {
        if (context.Exception is not ApiException ex) return;

        var http = context.HttpContext;
        var tempData = tempDataFactory.GetTempData(http);

        if (ex.Status == HttpStatusCode.Unauthorized && http.User.Identity?.IsAuthenticated == true)
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            tempData["Flash"] = "Your session ended. Sign in again to carry on.";
            tempData["FlashKind"] = "error";
            var back = HttpMethods.IsGet(http.Request.Method) ? http.Request.Path + http.Request.QueryString : "/";
            context.Result = new RedirectResult("/account/login?returnUrl=" + Uri.EscapeDataString(back));
        }
        else if (!HttpMethods.IsGet(http.Request.Method))
        {
            tempData["Flash"] = ex.Summary;
            tempData["FlashKind"] = "error";
            var referer = http.Request.Headers.Referer.ToString();
            context.Result = new RedirectResult(Uri.TryCreate(referer, UriKind.Absolute, out var uri) && uri.Host == http.Request.Host.Host
                ? uri.PathAndQuery
                : "/");
        }
        else
        {
            context.Result = new ViewResult
            {
                ViewName = "Problem",
                StatusCode = (int)ex.Status == 0 ? 502 : (int)ex.Status,
                ViewData = new ViewDataDictionary<ApiException>(
                    new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(),
                    context.ModelState) { Model = ex }
            };
        }

        context.ExceptionHandled = true;
    }
}
