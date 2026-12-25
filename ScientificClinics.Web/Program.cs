using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ScientificClinics.Infrastructure;
using System.Text;
using ScientificClinics.Infrastructure.DependencyInjection;
using ScientificClinics.Web.DependenyInjection;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Application.EmailService;
using ScientificClinics.Application.Options;
using ScientificClinics.Web.Security;

var builder = WebApplication.CreateBuilder(args);

 
builder.Services.AddDbContext<ApplicationDbContext>(o =>
{
    o.UseSqlServer(builder.Configuration.GetConnectionString("ScientificClinicsConnection"))
    .LogTo(Console.WriteLine, LogLevel.Information);
});


builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
               {
                   options.SignIn.RequireConfirmedAccount = false;

                   // Lockout is ON: 5 wrong passwords lock the account for 5 minutes.
                   // AccountController.Login calls CheckPasswordSignInAsync(lockoutOnFailure: true).
                   options.Lockout.AllowedForNewUsers = true;
                   options.Lockout.MaxFailedAccessAttempts = 5;
                   options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
               })
               .AddEntityFrameworkStores<ApplicationDbContext>();

// Where the cookie middleware sends people. AccessDenied used to be missing (404) for a signed-in user
// who opened a page they are not allowed to see; it now has a real page.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ReturnUrlParameter = "ReturnUrl";

    // A soft-deleted user must not stay signed in. Identity's security-stamp check (kept) only runs every
    // 30 minutes, so after it we also check on every request that the account still exists and is not deleted.
    var securityStampValidation = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        await securityStampValidation(context);
        if (context.Principal == null)
        {
            return; // already rejected by the security-stamp check
        }
        await ActiveUserValidator.ValidateAsync(context);
    };
});

// CORS was AllowAnyOrigin/AnyMethod/AnyHeader (S6). This site is a server-rendered MVC app: its own pages call
// its own endpoints (same origin), so no CORS policy is needed and none is registered. Browsers therefore block
// cross-origin reads of every response. Add a named policy with explicit origins here only if a real cross-origin
// client ever appears.
// Register infrastructure dependencies
builder.Services.AddInfrastructureDependencies();
// Register services for api dependencies
builder.Services.AddApiDependencies();
// Strongly-typed settings. Values come from user-secrets (Development) or environment variables (Production);
// real secrets must never be committed. See appsettings.json for the expected keys.
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(EmailSettings.SectionName));
builder.Services.Configure<AgoraOptions>(builder.Configuration.GetSection(AgoraOptions.SectionName));
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection(AppOptions.SectionName));
// Add services to the container.
// AutoValidateAntiforgeryToken: every POST/PUT/PATCH/DELETE must carry a valid antiforgery token.
// Forms must therefore use asp-action (which emits the token); a plain <form action="..."> does not.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
//builder.Services.AddAuthentication(options =>
//{
//    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
//})
//.AddJwtBearer(options =>
//{
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuer = true,
//        ValidateAudience = true,
//        ValidateLifetime = true,
//        ValidateIssuerSigningKey = true,
//        ValidIssuer = jwtSettings["Issuer"],
//        ValidAudience = jwtSettings["Audience"],
//        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]))
//    };
//});

// Default-deny: an endpoint with no [Authorize] and no [AllowAnonymous] requires a signed-in user.
// Public pages must opt out explicitly with [AllowAnonymous] (the test AnonymousAllowList pins the exact list).
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

 
app.Run();

// Lets ScientificClinics.Tests use WebApplicationFactory<Program> (top-level statements make Program internal).
public partial class Program { }
