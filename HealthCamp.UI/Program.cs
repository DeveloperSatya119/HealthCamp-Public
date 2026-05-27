using System.Security.Claims;
using HealthCamp.UI.Data;
using HealthCamp.UI.Middleware;
using HealthCamp.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<HealthCampDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IApplicationLogService, ApplicationLogService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnValidatePrincipal = async context =>
        {
            if (context.Properties.IssuedUtc is { } issuedUtc
                && DateTimeOffset.UtcNow - issuedUtc < TimeSpan.FromMinutes(5))
            {
                return;
            }

            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var passwordHash = context.Principal?.FindFirstValue("PasswordHash");
            if (!int.TryParse(userId, out var id) || string.IsNullOrWhiteSpace(passwordHash))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetRequiredService<HealthCampDbContext>();
            var user = await dbContext.Users
                .AsNoTracking()
                .Where(appUser => appUser.Id == id)
                .Select(appUser => new { appUser.IsActive, appUser.PasswordHash })
                .SingleOrDefaultAsync();

            if (user is null)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            if (!user.IsActive)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            if (user.PasswordHash != passwordHash)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            context.ShouldRenew = true;
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("RecordsRead", policy => policy.RequireRole("Admin", "Viewer", "User"));
    options.AddPolicy("RecordsWrite", policy => policy.RequireRole("Admin", "User"));
});

var app = builder.Build();
await UserSchemaMigrator.EnsureUserNameColumnAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(name: "default",pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

await app.RunAsync();
