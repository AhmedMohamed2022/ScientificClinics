using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ScientificClinics.Application.ReminderService;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using Xunit;

namespace ScientificClinics.Tests;

/// <summary>
/// Runs the real app against a THROW-AWAY SQL Server database (migrations applied, so the role seed is real).
/// Connection string: env var SC_TEST_CONNECTION, default Server=.;Database=ScientificClinicsDb_Tests;Trusted_Connection=True;TrustServerCertificate=True;
/// The database is dropped and recreated once per test run. Never point it at your real database.
/// ONE instance is shared by every test class of the "App" collection (see AppCollection), so the classes run one after
/// another against the same database; two instances would drop each other's database.
/// </summary>
public class SqlServerAppFactory : WebApplicationFactory<Program>
{
    private static readonly string Connection = Environment.GetEnvironmentVariable("SC_TEST_CONNECTION")
        ?? "Server=.;Database=ScientificClinicsDb_Tests;Trusted_Connection=True;TrustServerCertificate=True;";

    public SqlServerAppFactory()
    {
        if (!Connection.Contains("_Tests", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to run: the test database name must contain '_Tests'.");
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:ScientificClinicsConnection", Connection);

        // The reminder timer queries the database the moment the host starts (before the schema exists in the
        // throw-away database). Tests do not need it; Phase 3 turns it into a proper BackgroundService.
        builder.ConfigureServices(services =>
        {
            foreach (var d in services.Where(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(ReminderService)).ToList())
                services.Remove(d);
            // Fake values so the room and token code can run. Never real credentials.
            services.PostConfigure<ScientificClinics.Application.Options.AgoraOptions>(o =>
            {
                o.AppId = new string('a', 32);
                o.AppCertificate = new string('b', 32);
            });
        });
    }
}

[CollectionDefinition("App")]
public class AppCollection : ICollectionFixture<SqlServerAppFactory> { }

public sealed record TestUser(HttpClient Client, string Email, string Id);

/// <summary>
/// Shared helpers. Users are created through the real Register form (the first account becomes Admin) and logged in
/// through the real Login form; marketplace data (categories, clinics, schedules, reservations) is inserted straight
/// into the test database, which is much faster than driving the forms and does not write image files into wwwroot.
/// </summary>
public abstract class AppTestBase
{
    protected readonly SqlServerAppFactory Factory;
    protected const string Password = "Test@1234";
    protected const string AdminEmail = "admin@test.local";
    private static readonly SemaphoreSlim Gate = new(1, 1);   // the first registered account must be the Admin
    private static bool _adminCreated;

    protected AppTestBase(SqlServerAppFactory factory) => Factory = factory;

    protected HttpClient NewClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    protected static async Task<string> Token(HttpClient c, string url)
    {
        var html = await (await c.GetAsync(url)).Content.ReadAsStringAsync();
        var m = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        Assert.True(m.Success, "no antiforgery token on " + url);
        return m.Groups[1].Value;
    }

    protected async Task EnsureAdminExists()
    {
        await Gate.WaitAsync();
        try
        {
            if (_adminCreated) return;
            await Register(NewClient(), AdminEmail);   // first account => Admin (AccountService.RegisterAsync)
            _adminCreated = true;
        }
        finally { Gate.Release(); }
    }

    protected async Task Register(HttpClient c, string email)
    {
        var res = await c.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email, ["Password"] = Password, ["ConfirmPassword"] = Password, ["ArName"] = "اختبار",
            ["__RequestVerificationToken"] = await Token(c, "/Account/Register"),
        }));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
    }

    protected async Task<HttpClient> LoginAs(string email)
    {
        var c = NewClient();
        var res = await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email, ["Password"] = Password,
            ["__RequestVerificationToken"] = await Token(c, "/Account/Login"),
        }));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        return c;
    }

    protected async Task<HttpClient> NewUser() => (await NewAccount()).Client;

    /// <summary>A new, signed-in, ordinary user (role User) with a known e-mail and id.</summary>
    protected async Task<TestUser> NewAccount()
    {
        await EnsureAdminExists();
        var email = $"user{Guid.NewGuid():N}@test.local";
        await Register(NewClient(), email);
        return new TestUser(await LoginAs(email), email, UserId(email));
    }

    protected async Task<HttpClient> AdminClient()
    {
        await EnsureAdminExists();
        return await LoginAs(AdminEmail);
    }

    // ---- direct database access (seeding and assertions) ----
    protected T Db<T>(Func<ApplicationDbContext, T> work)
    {
        using var scope = Factory.Services.CreateScope();
        return work(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    protected string UserId(string email) => Db(db => db.Users.AsNoTracking().Single(u => u.Email == email).Id);

    protected (int ClinicId, int ScheduleId) SeedClinic(string ownerId, string name = "عيادة اختبار")
    {
        return Db(db =>
        {
            var cat = new ClinicCategory { Name = "قسم", Description = "d", ImageUrl = "x.png", CreatedAt = DateOnly.FromDateTime(DateTime.Today) };
            db.tblClinicCategory.Add(cat);
            db.SaveChanges();
            var sub = new ClinicSubCategory { Name = "فرعي", Description = "d", ImageUrl = "x.png", ClinicCategoryId = cat.Id, CreatedAt = DateOnly.FromDateTime(DateTime.Today) };
            db.clinicSubCategories.Add(sub);
            db.SaveChanges();
            var clinic = new Clinic
            {
                Name = name, Description = "d", Mobile = "123", ApplicationUserId = ownerId, Fees = 5, ImageUrl = "x.png",
                ClinicCategoryId = cat.Id, ClinicSubCategoryId = sub.Id, IsVerified = true, CreatedAt = DateOnly.FromDateTime(DateTime.Today)
            };
            db.tblClinic.Add(clinic);
            db.SaveChanges();
            var schedule = new AppointmentSchedule { ClinicId = clinic.Id, day = 1, from = new TimeOnly(9, 0), to = new TimeOnly(17, 0) };
            db.appointmentSchedules.Add(schedule);
            db.SaveChanges();
            return (clinic.Id, schedule.Id);
        });
    }

    /// <summary>Default: an unanswered request 3 days ahead with no money held (a booking made before holds existed).</summary>
    protected int SeedReservation(int clinicId, string patientId, decimal fees = 10m, bool? approved = null, int days = 3)
    {
        return Db(db =>
        {
            var date = DateOnly.FromDateTime(DateTime.Today.AddDays(days));
            var r = new ClinicReservation
            {
                ClinicId = clinicId, PatientUserId = patientId, Approved = approved, ConsultationTimeinMinutes = 30, FeesConsultationTimeinMinutes = fees, IsPaid = true,
                AppointmentDate = date, DayOfWeek = (int)date.DayOfWeek, BookingDate = DateTime.Now,
                startTime = new TimeOnly(9, 0), endTime = new TimeOnly(9, 30)
            };
            db.clinicReservation.Add(r);
            db.SaveChanges();
            return r.Id;
        });
    }

    protected void SetBalance(string userId, decimal balance) =>
        Db(db => { var u = db.Users.Single(x => x.Id == userId); u.Balance = balance; db.SaveChanges(); return 0; });

    // ---- requests ----
    /// <summary>POST with a valid antiforgery token taken from a page the same client just opened.</summary>
    protected static async Task<HttpResponseMessage> PostForm(HttpClient c, string url, params (string Key, string Value)[] fields)
    {
        var form = fields.ToDictionary(f => f.Key, f => f.Value);
        form["__RequestVerificationToken"] = await Token(c, "/");
        return await c.PostAsync(url, new FormUrlEncodedContent(form));
    }

    /// <summary>POST with NO token (what an anonymous attacker or a script would send).</summary>
    protected static Task<HttpResponseMessage> PostBare(HttpClient c, string url, params (string Key, string Value)[] fields) =>
        c.PostAsync(url, new FormUrlEncodedContent(fields.ToDictionary(f => f.Key, f => f.Value)));

    protected static string Where(HttpResponseMessage r) => r.Headers.Location?.OriginalString ?? "";

    protected static void AssertLoginRedirect(HttpResponseMessage r, string what)
    {
        Assert.True(r.StatusCode == HttpStatusCode.Redirect && Where(r).Contains("/Account/Login") && Where(r).Contains("ReturnUrl"),
            $"{what}: expected a redirect to the login page, got {(int)r.StatusCode} {Where(r)}");
    }

    protected static void AssertAccessDenied(HttpResponseMessage r, string what)
    {
        Assert.True(r.StatusCode == HttpStatusCode.Redirect && Where(r).Contains("/Account/AccessDenied"),
            $"{what}: expected the AccessDenied redirect, got {(int)r.StatusCode} {Where(r)}");
    }
}
