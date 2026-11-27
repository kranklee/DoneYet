using DoneYet.Client.Controllers;
using DoneYet.Client.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddControllersWithViews(options => options.Filters.Add<ApiExceptionFilter>());
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<Clock>();
builder.Services.AddSingleton<WireLog>();
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddTransient<WireLogHandler>();

// ---------- The API client ----------
// Api:BaseUrl  -> the API itself (http://localhost:5080/) or the Apigee proxy (https://<org>-eval.apigee.net/doneyet/)
// Api:ApiKey   -> the Apigee app's consumer key. Empty when talking to the API directly.
builder.Services
    .AddHttpClient<DoneYetApi>(http =>
    {
        var baseUrl = config["Api:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl)) throw new InvalidOperationException("Api:BaseUrl is not configured.");
        if (!baseUrl.EndsWith('/')) baseUrl += "/"; // keeps an Apigee base path like /doneyet when joining relative URLs

        http.BaseAddress = new Uri(baseUrl);
        http.Timeout = TimeSpan.FromSeconds(20);

        var apiKey = config["Api:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
            http.DefaultRequestHeaders.Add(config["Api:ApiKeyHeader"] ?? "x-apikey", apiKey);
    })
    .AddHttpMessageHandler<WireLogHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();

// ---------- Sign-in ----------
// The API issues a JWT; the client keeps it inside its own encrypted auth cookie.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "doneyet.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/account/login";
        options.AccessDeniedPath = "/account/login";
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
