using System.Net;
using System.Text.RegularExpressions;
using Xunit;

namespace ScientificClinics.Tests;

/// <summary>
/// Navigation smoke tests. The factory, the helpers (Register / LoginAs / NewUser / Token ...) and the throw-away
/// database now live in AppTestBase.cs and are shared with AuthorizationTests.
/// </summary>
[Collection("App")]
public class NavSmokeTests : AppTestBase
{
    public NavSmokeTests(SqlServerAppFactory factory) : base(factory) { }

    private static async Task<string> Home(HttpClient c) => await (await c.GetAsync("/")).Content.ReadAsStringAsync();

    private static IEnumerable<string> NavLinks(string html) =>
        Regex.Matches(html, @"<nav\b.*?</nav>", RegexOptions.Singleline).SelectMany(n =>
            Regex.Matches(n.Value, @"href=""(/[^""#]*)""").Select(h => h.Groups[1].Value)).Distinct();

    [Fact]
    public async Task Anonymous_nav_has_login_and_no_user_or_admin_links()
    {
        var html = await Home(NewClient());
        var links = NavLinks(html).ToList();
        Assert.Contains("/Account/Login", links);
        Assert.DoesNotContain(links, l => l.StartsWith("/Clinic", StringComparison.OrdinalIgnoreCase) || l.StartsWith("/User", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("user-menu-button", html);
        Assert.DoesNotContain("/Account/Logout", html);
    }

    [Fact]
    public async Task User_nav_has_the_three_user_pages_and_each_opens()
    {
        var c = await NewUser();
        var links = NavLinks(await Home(c)).ToList();
        Assert.Contains("/Clinic/Get", links);
        Assert.Contains("/ClinicReservation/BookingsOnMyClinics", links);
        Assert.Contains("/ClinicReservation/MyBookings", links);
        Assert.DoesNotContain(links, l => l.StartsWith("/ClinicCategory") || l.StartsWith("/User"));
        foreach (var l in new[] { "/Clinic/Get", "/ClinicReservation/BookingsOnMyClinics", "/ClinicReservation/MyBookings" })
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(l)).StatusCode);
    }

    [Fact]
    public async Task Admin_nav_has_admin_pages_and_each_opens()
    {
        await EnsureAdminExists();
        var c = await LoginAs("admin@test.local");
        var links = NavLinks(await Home(c)).ToList();
        foreach (var l in new[] { "/ClinicCategory", "/User", "/Clinic", "/ClinicReservation" })
            Assert.Contains(links, x => x.TrimEnd('/') .StartsWith(l, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("/ClinicReservation/MyBookings", links);
        foreach (var l in links.Where(x => !x.StartsWith("/Account")))
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(l)).StatusCode);
    }

    [Fact]
    public async Task Admin_is_redirected_to_Index_from_the_user_pages()
    {
        await EnsureAdminExists();
        var c = await LoginAs("admin@test.local");
        foreach (var (from, to) in new[] { ("/Clinic/Get", "/Clinic"), ("/ClinicReservation/MyBookings", "/ClinicReservation"), ("/ClinicReservation/BookingsOnMyClinics", "/ClinicReservation") })
        {
            var res = await c.GetAsync(from);
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.StartsWith(to, res.Headers.Location!.OriginalString, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task User_opening_an_admin_page_gets_the_AccessDenied_page_not_404()
    {
        var c = await NewUser();
        var res = await c.GetAsync("/User");
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/Account/AccessDenied", res.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(res.Headers.Location)).StatusCode);
    }

    [Fact]
    public async Task Login_ignores_an_external_ReturnUrl_and_honours_a_local_one()
    {
        await EnsureAdminExists();
        async Task<string> LoginWith(string returnUrl)
        {
            var c = NewClient();
            var res = await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = "admin@test.local", ["Password"] = Password, ["ReturnUrl"] = returnUrl,
                ["__RequestVerificationToken"] = await Token(c, "/Account/Login"),
            }));
            return res.Headers.Location!.OriginalString;
        }
        Assert.Equal("/", await LoginWith("https://evil.example/"));
        Assert.Equal("/Clinic", await LoginWith("/Clinic"));
    }

    [Fact]
    public async Task Post_without_antiforgery_token_is_rejected()
    {
        var c = await NewUser();
        var res = await c.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task State_changing_actions_reject_GET()
    {
        var c = await NewUser();
        foreach (var url in new[] { "/Clinic/Delete/1", "/Clinic/Verified/1", "/ClinicCategory/Delete/1", "/ClinicSubCategory/Delete/1",
                                    "/AppointmentSchedule/Delete/1", "/ClinicReservation/Approved?Id=1&approved=true",
                                    "/ClinicReservation/Cancel1?Id=1", "/ClinicReservation/Cancel2?Id=1" })
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await c.GetAsync(url)).StatusCode);
    }
}
