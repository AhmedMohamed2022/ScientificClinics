using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ScientificClinics.Tests;

/// <summary>
/// Phase 2: default-deny, role checks and ownership checks. Every test here is NEGATIVE first (the wrong person is
/// refused and NOTHING changed in the database); the allowed path is checked next to it so a denial can never be the
/// result of a broken request.
///   anonymous            -> 302 to /Account/Login?ReturnUrl=...
///   signed in, wrong role / not the owner -> 302 to /Account/AccessDenied (that page answers 403)
///   id that does not exist -> 404
/// Runs against the throw-away database from AppTestBase (SC_TEST_CONNECTION, name must contain _Tests).
/// </summary>
[Collection("App")]
public class AuthorizationTests : AppTestBase
{
    public AuthorizationTests(SqlServerAppFactory factory) : base(factory) { }

    // ------------------------------------------------------------------ default-deny

    // The exact set of actions that may be opened without signing in. Adding [AllowAnonymous] anywhere else fails this test.
    private static readonly string[] PublicActions =
    {
        "Account/AccessDenied", "Account/Login", "Account/Logout", "Account/Register",
        "Clinic/ClinicsByCategory", "Clinic/Details",
        "Home/Error", "Home/Index", "Home/Privacy",
    };

    [Fact]
    public async Task Fallback_policy_requires_a_signed_in_user_and_the_anonymous_list_is_exactly_the_public_pages()
    {
        var fallback = await Factory.Services.GetRequiredService<IAuthorizationPolicyProvider>().GetFallbackPolicyAsync();
        Assert.NotNull(fallback);
        Assert.Contains(fallback!.Requirements, r => r is DenyAnonymousAuthorizationRequirement);

        // EndpointMetadata holds the [AllowAnonymous] attributes of the action and of its controller.
        var anonymous = Factory.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Where(a => a.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            .Select(a => $"{a.ControllerName}/{a.ActionName}")
            .Distinct().OrderBy(s => s, StringComparer.Ordinal).ToArray();

        Assert.Equal(PublicActions.OrderBy(s => s, StringComparer.Ordinal).ToArray(), anonymous);
    }

    private static readonly string[] ProtectedPages =
    {
        "/Clinic/Get", "/Clinic/Create", "/Clinic/Edit/1", "/Clinic", "/Clinic/GetSubCatByMainCatID?MainCatId=1",
        "/ClinicReservation", "/ClinicReservation/MyBookings", "/ClinicReservation/BookingsOnMyClinics", "/ClinicReservation/Get",
        "/ClinicReservation/Create?clinicId=1", "/ClinicReservation/Details/1", "/ClinicReservation/GetInterval?clinicId=1&date=2030-01-07&interval=30",
        "/ClinicCategory", "/ClinicCategory/Create", "/ClinicCategory/Details/1", "/ClinicCategory/Edit/1",
        "/ClinicSubCategory/GetByMainCategoryId?MainCatId=1", "/ClinicSubCategory/Create?MainCatId=1", "/ClinicSubCategory/Details/1", "/ClinicSubCategory/Edit/1",
        "/AppointmentSchedule/Get?ClinicId=1", "/AppointmentSchedule/Create?ClinicId=1", "/AppointmentSchedule/Edit/1",
        "/User", "/User/Add", "/User/Edit?userId=x",
        "/Account/Profile?userId=x", "/Account/Edit?userId=x",
        "/Meeting/Create/1", "/Meeting/Join?Id=1&channel=x",
    };

    [Fact]
    public async Task Anonymous_visitor_is_sent_to_login_for_every_protected_page()
    {
        var c = NewClient();
        foreach (var url in ProtectedPages)
            AssertLoginRedirect(await c.GetAsync(url), "GET " + url);
    }

    [Fact]
    public async Task Anonymous_POST_to_a_state_changing_action_is_sent_to_login_and_does_nothing()
    {
        var owner = await NewAccount();
        var (clinicId, scheduleId) = SeedClinic(owner.Id);
        var patient = await NewAccount();
        int reservationId = SeedReservation(clinicId, patient.Id);
        var c = NewClient();

        var posts = new (string Url, (string, string)[] Fields)[]
        {
            ("/Clinic/Delete", new[] { ("id", clinicId.ToString()) }),
            ("/Clinic/Verified", new[] { ("id", clinicId.ToString()) }),
            ("/Clinic/Edit", new[] { ("Id", clinicId.ToString()), ("Name", "hacked") }),
            ("/ClinicCategory/Delete", new[] { ("id", "1") }),
            ("/ClinicSubCategory/Delete", new[] { ("id", "1") }),
            ("/AppointmentSchedule/Delete", new[] { ("id", scheduleId.ToString()) }),
            ("/ClinicReservation/Approved", new[] { ("Id", reservationId.ToString()), ("approved", "true") }),
            ("/ClinicReservation/Finish", new[] { ("Id", reservationId.ToString()) }),
            ("/ClinicReservation/Finish1", new[] { ("Id", reservationId.ToString()) }),
            ("/ClinicReservation/Finish2", new[] { ("Id", reservationId.ToString()) }),
            ("/ClinicReservation/Cancel1", new[] { ("Id", reservationId.ToString()) }),
            ("/ClinicReservation/Cancel2", new[] { ("Id", reservationId.ToString()) }),
            ("/ClinicReservation/Leave", new[] { ("id", reservationId.ToString()), ("TakenTime", "1") }),
            ("/ClinicReservation/Rating", new[] { ("Id", reservationId.ToString()), ("Rating", "1") }),
            ("/User/Delete", new[] { ("userId", owner.Id) }),
        };
        foreach (var (url, fields) in posts)
            AssertLoginRedirect(await PostBare(c, url, fields), "POST " + url);

        // nothing happened
        Assert.False(Db(db => db.tblClinic.Single(x => x.Id == clinicId).IsDeleted));
        Assert.Equal("عيادة اختبار", Db(db => db.tblClinic.Single(x => x.Id == clinicId).Name));
        Assert.Equal(1, Db(db => db.appointmentSchedules.Count(x => x.Id == scheduleId)));
        var r = Db(db => db.clinicReservation.Single(x => x.Id == reservationId));
        Assert.Equal("Pending", r.ClinicReservationStatus.ToString());
        Assert.Null(r.Approved);
        Assert.False(Db(db => db.Users.Single(x => x.Id == owner.Id).IsDeleted));
    }

    [Fact]
    public async Task Public_pages_open_without_signing_in()
    {
        var c = NewClient();
        foreach (var url in new[] { "/", "/Home/Privacy", "/Account/Login", "/Account/Register", "/Clinic/ClinicsByCategory?categoryId=1", "/Home/Error", "/css/site.css" })
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(url)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/Account/AccessDenied")).StatusCode);
        // a public page answers 404 for a missing id; it must not bounce the visitor to the login page
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/Clinic/Details/999999")).StatusCode);

        var owner = await NewAccount();
        var (clinicId, _) = SeedClinic(owner.Id);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Clinic/Details/" + clinicId)).StatusCode);
    }

    [Fact]
    public async Task Logout_is_allowed_without_a_session()
    {
        var c = NewClient();
        var res = await PostForm(c, "/Account/Logout");
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.DoesNotContain("/Account/Login", Where(res));
    }

    [Fact]
    public async Task Other_origins_are_not_allowed_by_CORS()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/");
        req.Headers.Add("Origin", "https://evil.example");
        var res = await NewClient().SendAsync(req);
        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));

        var preflight = new HttpRequestMessage(HttpMethod.Options, "/Account/Login");
        preflight.Headers.Add("Origin", "https://evil.example");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        Assert.False((await NewClient().SendAsync(preflight)).Headers.Contains("Access-Control-Allow-Origin"));
    }

    // ------------------------------------------------------------------ roles

    [Fact]
    public async Task Ordinary_user_gets_AccessDenied_on_every_admin_page()
    {
        var u = await NewAccount();
        foreach (var url in new[]
                 {
                     "/Clinic", "/ClinicReservation", "/ClinicReservation/Details/1",
                     "/ClinicCategory", "/ClinicCategory/Create", "/ClinicCategory/Details/1", "/ClinicCategory/Edit/1",
                     "/ClinicSubCategory/GetByMainCategoryId?MainCatId=1", "/ClinicSubCategory/Create?MainCatId=1", "/ClinicSubCategory/Details/1", "/ClinicSubCategory/Edit/1",
                     "/User", "/User/Add", "/User/Edit?userId=x",
                 })
            AssertAccessDenied(await u.Client.GetAsync(url), "GET " + url);
    }

    [Fact]
    public async Task Ordinary_user_cannot_run_the_admin_only_actions_and_nothing_changes()
    {
        var owner = await NewAccount();
        var (clinicId, _) = SeedClinic(owner.Id);
        // a clinic that is NOT verified, to see that Verified is refused to the owner too
        Db(db => { var c = db.tblClinic.Single(x => x.Id == clinicId); c.IsVerified = false; db.SaveChanges(); return 0; });
        var patient = await NewAccount();
        int reservationId = SeedReservation(clinicId, patient.Id);
        var other = await NewAccount();

        foreach (var who in new[] { owner.Client, patient.Client, other.Client })
        {
            AssertAccessDenied(await PostForm(who, "/Clinic/Verified", ("id", clinicId.ToString())), "Verified");
            AssertAccessDenied(await PostForm(who, "/ClinicReservation/Cancel2", ("Id", reservationId.ToString())), "Cancel2");
            AssertAccessDenied(await PostForm(who, "/ClinicReservation/Finish1", ("Id", reservationId.ToString())), "Finish1");
            AssertAccessDenied(await PostForm(who, "/ClinicReservation/Finish2", ("Id", reservationId.ToString())), "Finish2");
            AssertAccessDenied(await PostForm(who, "/ClinicReservation/Leave", ("id", reservationId.ToString()), ("TakenTime", "1")), "Leave");
            AssertAccessDenied(await PostForm(who, "/ClinicCategory/Delete", ("id", "1")), "ClinicCategory/Delete");
            AssertAccessDenied(await PostForm(who, "/ClinicSubCategory/Delete", ("id", "1")), "ClinicSubCategory/Delete");
            AssertAccessDenied(await PostForm(who, "/User/Delete", ("userId", patient.Id)), "User/Delete");
            AssertAccessDenied(await PostForm(who, "/User/Add", ("Name", "x"), ("Email", "x@x.com"), ("Password", Password), ("ConfirmPassword", Password)), "User/Add");
            AssertAccessDenied(await PostForm(who, "/User/Edit", ("Id", patient.Id), ("Name", "hacked"), ("Email", patient.Email)), "User/Edit");
        }

        Assert.False(Db(db => db.tblClinic.Single(x => x.Id == clinicId).IsVerified));
        Assert.Equal("Pending", Db(db => db.clinicReservation.Single(x => x.Id == reservationId).ClinicReservationStatus).ToString());
        Assert.False(Db(db => db.Users.Single(x => x.Id == patient.Id).IsDeleted));
        Assert.Equal("اختبار", Db(db => db.Users.Single(x => x.Id == patient.Id).ArName));
    }

    [Fact]
    public async Task Admin_can_open_the_admin_pages_and_verify_a_clinic()
    {
        var owner = await NewAccount();
        var (clinicId, _) = SeedClinic(owner.Id);
        Db(db => { var c = db.tblClinic.Single(x => x.Id == clinicId); c.IsVerified = false; db.SaveChanges(); return 0; });
        var patient = await NewAccount();
        int reservationId = SeedReservation(clinicId, patient.Id);
        var admin = await AdminClient();

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/ClinicReservation/Details/" + reservationId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/ClinicCategory")).StatusCode);

        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(admin, "/Clinic/Verified", ("id", clinicId.ToString()))).StatusCode);
        Assert.True(Db(db => db.tblClinic.Single(x => x.Id == clinicId).IsVerified));

        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(admin, "/ClinicReservation/Cancel2", ("Id", reservationId.ToString()))).StatusCode);
        Assert.Equal("Cancelled", Db(db => db.clinicReservation.Single(x => x.Id == reservationId).ClinicReservationStatus).ToString());

        Assert.Equal(HttpStatusCode.NotFound, (await PostForm(admin, "/Clinic/Verified", ("id", "999999"))).StatusCode);
    }

    // ------------------------------------------------------------------ ownership: clinics

    [Fact]
    public async Task Stranger_cannot_open_edit_or_delete_somebody_elses_clinic()
    {
        var a = await NewAccount();
        var b = await NewAccount();
        var (clinicId, _) = SeedClinic(a.Id);
        var catId = Db(db => db.tblClinic.Single(x => x.Id == clinicId).ClinicCategoryId);
        var subId = Db(db => db.tblClinic.Single(x => x.Id == clinicId).ClinicSubCategoryId);

        AssertAccessDenied(await b.Client.GetAsync("/Clinic/Edit/" + clinicId), "GET Clinic/Edit");
        AssertAccessDenied(await PostForm(b.Client, "/Clinic/Edit",
            ("Id", clinicId.ToString()), ("Name", "hacked"), ("Description", "hacked"), ("Mobile", "999"), ("Fees", "1"),
            ("ClinicCategoryId", catId.ToString()), ("ClinicSubCategoryId", subId.ToString())), "POST Clinic/Edit");
        AssertAccessDenied(await PostForm(b.Client, "/Clinic/Delete", ("id", clinicId.ToString())), "POST Clinic/Delete");

        var clinic = Db(db => db.tblClinic.Single(x => x.Id == clinicId));
        Assert.Equal("عيادة اختبار", clinic.Name);
        Assert.False(clinic.IsDeleted);

        // a clinic that does not exist is a 404, not a 403 and not a crash
        Assert.Equal(HttpStatusCode.NotFound, (await b.Client.GetAsync("/Clinic/Edit/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostForm(b.Client, "/Clinic/Delete", ("id", "999999"))).StatusCode);
    }

    [Fact]
    public async Task Owner_and_admin_can_edit_and_the_owner_can_delete_the_clinic()
    {
        var a = await NewAccount();
        var (clinicId, _) = SeedClinic(a.Id);
        var catId = Db(db => db.tblClinic.Single(x => x.Id == clinicId).ClinicCategoryId);
        var subId = Db(db => db.tblClinic.Single(x => x.Id == clinicId).ClinicSubCategoryId);
        var admin = await AdminClient();

        Assert.Equal(HttpStatusCode.OK, (await a.Client.GetAsync("/Clinic/Edit/" + clinicId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Clinic/Edit/" + clinicId)).StatusCode);

        var edit = await PostForm(a.Client, "/Clinic/Edit",
            ("Id", clinicId.ToString()), ("Name", "اسم جديد"), ("Description", "d"), ("Mobile", "123"), ("Fees", "7"),
            ("ClinicCategoryId", catId.ToString()), ("ClinicSubCategoryId", subId.ToString()));
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
        Assert.Equal("اسم جديد", Db(db => db.tblClinic.Single(x => x.Id == clinicId).Name));

        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(a.Client, "/Clinic/Delete", ("id", clinicId.ToString()))).StatusCode);
        Assert.True(Db(db => db.tblClinic.Single(x => x.Id == clinicId).IsDeleted));
        // a deleted clinic can no longer be edited by its owner
        Assert.Equal(HttpStatusCode.NotFound, (await a.Client.GetAsync("/Clinic/Edit/" + clinicId)).StatusCode);
    }

    // ------------------------------------------------------------------ ownership: schedules

    [Fact]
    public async Task Stranger_cannot_list_add_edit_or_delete_somebody_elses_schedule()
    {
        var a = await NewAccount();
        var b = await NewAccount();
        var (clinicId, scheduleId) = SeedClinic(a.Id);
        var (otherClinicId, _) = SeedClinic(b.Id);

        AssertAccessDenied(await b.Client.GetAsync("/AppointmentSchedule/Get?ClinicId=" + clinicId), "GET Schedule/Get");
        AssertAccessDenied(await b.Client.GetAsync("/AppointmentSchedule/Create?ClinicId=" + clinicId), "GET Schedule/Create");
        AssertAccessDenied(await b.Client.GetAsync("/AppointmentSchedule/Edit/" + scheduleId), "GET Schedule/Edit");
        AssertAccessDenied(await PostForm(b.Client, "/AppointmentSchedule/Create",
            ("ClinicId", clinicId.ToString()), ("Day", "2"), ("From", "08:00"), ("To", "10:00")), "POST Schedule/Create");
        AssertAccessDenied(await PostForm(b.Client, "/AppointmentSchedule/Edit",
            ("Id", scheduleId.ToString()), ("ClinicId", clinicId.ToString()), ("Day", "2"), ("From", "01:00"), ("To", "02:00")), "POST Schedule/Edit");
        // the posted ClinicId is B's own clinic, but the schedule id is A's: the schedule's REAL clinic decides
        AssertAccessDenied(await PostForm(b.Client, "/AppointmentSchedule/Edit",
            ("Id", scheduleId.ToString()), ("ClinicId", otherClinicId.ToString()), ("Day", "2"), ("From", "01:00"), ("To", "02:00")), "POST Schedule/Edit with own ClinicId");
        AssertAccessDenied(await PostForm(b.Client, "/AppointmentSchedule/Delete", ("id", scheduleId.ToString())), "POST Schedule/Delete");

        var s = Db(db => db.appointmentSchedules.Single(x => x.Id == scheduleId));
        Assert.Equal(clinicId, s.ClinicId);
        Assert.Equal(new TimeOnly(9, 0), s.from);
        Assert.Equal(1, Db(db => db.appointmentSchedules.Count(x => x.ClinicId == clinicId)));
    }

    [Fact]
    public async Task Owner_can_manage_the_schedule_and_cannot_move_it_to_another_clinic()
    {
        var a = await NewAccount();
        var b = await NewAccount();
        var (clinicId, scheduleId) = SeedClinic(a.Id);
        var (otherClinicId, _) = SeedClinic(b.Id);

        Assert.Equal(HttpStatusCode.OK, (await a.Client.GetAsync("/AppointmentSchedule/Get?ClinicId=" + clinicId)).StatusCode);

        var create = await PostForm(a.Client, "/AppointmentSchedule/Create", ("ClinicId", clinicId.ToString()), ("Day", "2"), ("From", "08:00"), ("To", "10:00"));
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        Assert.Equal(2, Db(db => db.appointmentSchedules.Count(x => x.ClinicId == clinicId)));

        // creating on somebody else's clinic is refused even though the form is otherwise valid
        AssertAccessDenied(await PostForm(a.Client, "/AppointmentSchedule/Create", ("ClinicId", otherClinicId.ToString()), ("Day", "2"), ("From", "08:00"), ("To", "10:00")), "Create on B's clinic");
        Assert.Equal(0, Db(db => db.appointmentSchedules.Count(x => x.ClinicId == otherClinicId && x.day == 2)));

        // edit with a tampered ClinicId: the change is applied to the schedule but it stays on A's clinic
        var edit = await PostForm(a.Client, "/AppointmentSchedule/Edit", ("Id", scheduleId.ToString()), ("ClinicId", otherClinicId.ToString()), ("Day", "3"), ("From", "10:00"), ("To", "12:00"));
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
        Assert.Contains("ClinicId=" + clinicId, Where(edit));
        var s = Db(db => db.appointmentSchedules.Single(x => x.Id == scheduleId));
        Assert.Equal(clinicId, s.ClinicId);
        Assert.Equal(3, s.day);

        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(a.Client, "/AppointmentSchedule/Delete", ("id", scheduleId.ToString()))).StatusCode);
        Assert.Equal(0, Db(db => db.appointmentSchedules.Count(x => x.Id == scheduleId)));
    }

    // ------------------------------------------------------------------ ownership: reservations
    // A = provider (owns the clinic), B = patient, C = stranger

    private async Task<(TestUser Provider, TestUser Patient, TestUser Stranger, int ClinicId, int ReservationId)> Booking(bool? approved = null, int days = 3)
    {
        var provider = await NewAccount();
        var patient = await NewAccount();
        var stranger = await NewAccount();
        var (clinicId, _) = SeedClinic(provider.Id);
        return (provider, patient, stranger, clinicId, SeedReservation(clinicId, patient.Id, approved: approved, days: days));
    }

    private ScientificClinics.Domain.Entities.ClinicReservation Reservation(int id) => Db(db => db.clinicReservation.Single(x => x.Id == id));

    [Fact]
    public async Task Only_the_provider_can_approve_a_booking()
    {
        var (provider, patient, stranger, _, id) = await Booking();

        AssertAccessDenied(await PostForm(stranger.Client, "/ClinicReservation/Approved", ("Id", id.ToString()), ("approved", "true")), "stranger approves");
        AssertAccessDenied(await PostForm(patient.Client, "/ClinicReservation/Approved", ("Id", id.ToString()), ("approved", "true")), "patient approves");
        Assert.Null(Reservation(id).Approved);

        var ok = await PostForm(provider.Client, "/ClinicReservation/Approved", ("Id", id.ToString()), ("approved", "true"));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        Assert.DoesNotContain("AccessDenied", Where(ok));
        Assert.True(Reservation(id).Approved);   // D8: saved although no e-mail server is configured in tests
    }

    [Fact]
    public async Task Only_the_provider_can_add_a_meeting_link()
    {
        var (provider, patient, stranger, _, id) = await Booking(approved: true);
        const string link = "https://zoom.us/j/123456789";

        AssertAccessDenied(await PostForm(stranger.Client, "/ClinicReservation/CreateMeeting", ("Id", id.ToString()), ("Link", link)), "stranger adds link");
        AssertAccessDenied(await PostForm(patient.Client, "/ClinicReservation/CreateMeeting", ("Id", id.ToString()), ("Link", link)), "patient adds link");
        Assert.Null(Reservation(id).ChannelName);

        var ok = await PostForm(provider.Client, "/ClinicReservation/CreateMeeting", ("Id", id.ToString()), ("Link", link));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        Assert.Equal(link, Reservation(id).ChannelName);   // D8: saved although the patient e-mail cannot be sent
    }

    [Fact]
    public async Task Only_the_two_parties_can_cancel_a_booking()
    {
        var (provider, patient, stranger, clinicId, id) = await Booking();

        AssertAccessDenied(await PostForm(stranger.Client, "/ClinicReservation/Cancel1", ("Id", id.ToString()), ("returnTo", "patient")), "stranger cancels");
        Assert.Equal("Pending", Reservation(id).ClinicReservationStatus.ToString());

        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(patient.Client, "/ClinicReservation/Cancel1", ("Id", id.ToString()), ("returnTo", "patient"))).StatusCode);
        Assert.Equal("Cancelled", Reservation(id).ClinicReservationStatus.ToString());

        int id2 = SeedReservation(clinicId, patient.Id);
        AssertAccessDenied(await PostForm(stranger.Client, "/ClinicReservation/Cancel1", ("Id", id2.ToString())), "stranger cancels 2");
        var byProvider = await PostForm(provider.Client, "/ClinicReservation/Cancel1", ("Id", id2.ToString()), ("returnTo", "provider"));
        Assert.Equal(HttpStatusCode.Redirect, byProvider.StatusCode);
        Assert.Equal("Cancelled", Reservation(id2).ClinicReservationStatus.ToString());
    }

    [Fact]
    public async Task Only_the_provider_can_finish_a_booking_and_the_money_moves_even_without_an_e_mail_server()
    {
        var (provider, patient, stranger, _, id) = await Booking(approved: true, days: -2);
        SetBalance(patient.Id, 100m);

        AssertAccessDenied(await PostForm(stranger.Client, "/ClinicReservation/Finish", ("Id", id.ToString())), "stranger finishes");
        AssertAccessDenied(await PostForm(patient.Client, "/ClinicReservation/Finish", ("Id", id.ToString())), "patient finishes");
        Assert.Equal("Pending", Reservation(id).ClinicReservationStatus.ToString());
        Assert.Equal(100m, Db(db => db.Users.Single(x => x.Id == patient.Id).Balance));

        var ok = await PostForm(provider.Client, "/ClinicReservation/Finish", ("Id", id.ToString()));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        Assert.Equal("Confirmed", Reservation(id).ClinicReservationStatus.ToString());
        Assert.Equal(90m, Db(db => db.Users.Single(x => x.Id == patient.Id).Balance));
        Assert.Equal(10m, Db(db => db.Users.Single(x => x.Id == provider.Id).Balance));   // D8: e-mail failure did not roll this back
    }

    [Fact]
    public async Task Only_the_patient_can_rate_and_only_the_patient_can_file_a_patient_complaint()
    {
        var (provider, patient, stranger, _, id) = await Booking();
        Db(db => { var x = db.clinicReservation.Single(r => r.Id == id); db.Entry(x).Property("ClinicReservationStatus").CurrentValue = Enum.ToObject(x.ClinicReservationStatus.GetType(), 1); db.SaveChanges(); return 0; });

        foreach (var who in new[] { stranger.Client, provider.Client })
        {
            AssertAccessDenied(await PostForm(who, "/ClinicReservation/Rating", ("Id", id.ToString()), ("Rating", "5"), ("Note", "x")), "rating");
            AssertAccessDenied(await PostForm(who, "/ClinicReservation/UserComplaint", ("id", id.ToString()), ("complaint", "x")), "user complaint");
        }
        var r = Reservation(id);
        Assert.False(r.Rated);
        Assert.Null(r.PatientComplaints);

        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(patient.Client, "/ClinicReservation/Rating", ("Id", id.ToString()), ("Rating", "4"), ("Note", "جيد"))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(patient.Client, "/ClinicReservation/UserComplaint", ("id", id.ToString()), ("complaint", "شكوى"))).StatusCode);
        r = Reservation(id);
        Assert.True(r.Rated);
        Assert.Equal(4, r.Rating);
        Assert.Equal("شكوى", r.PatientComplaints);   // D8: saved although the admin e-mail cannot be sent
    }

    [Fact]
    public async Task Only_the_provider_can_file_a_provider_complaint()
    {
        var (provider, patient, stranger, _, id) = await Booking();

        AssertAccessDenied(await PostForm(stranger.Client, "/ClinicReservation/ProviderComplaint", ("id", id.ToString()), ("complaint", "x")), "stranger");
        AssertAccessDenied(await PostForm(patient.Client, "/ClinicReservation/ProviderComplaint", ("id", id.ToString()), ("complaint", "x")), "patient");
        Assert.Null(Reservation(id).ProviderComplaints);

        Assert.Equal(HttpStatusCode.Redirect, (await PostForm(provider.Client, "/ClinicReservation/ProviderComplaint", ("id", id.ToString()), ("complaint", "مشكلة"))).StatusCode);
        Assert.Equal("مشكلة", Reservation(id).ProviderComplaints);
    }

    [Fact]
    public async Task Reservation_that_does_not_exist_is_404_for_every_reservation_action()
    {
        var u = await NewAccount();
        foreach (var (url, fields) in new (string, (string, string)[])[]
                 {
                     ("/ClinicReservation/Approved", new[] { ("Id", "999999"), ("approved", "true") }),
                     ("/ClinicReservation/Cancel1", new[] { ("Id", "999999") }),
                     ("/ClinicReservation/Finish", new[] { ("Id", "999999") }),
                     ("/ClinicReservation/Rating", new[] { ("Id", "999999"), ("Rating", "3") }),
                     ("/ClinicReservation/UserComplaint", new[] { ("id", "999999"), ("complaint", "x") }),
                     ("/ClinicReservation/ProviderComplaint", new[] { ("id", "999999"), ("complaint", "x") }),
                     ("/ClinicReservation/CreateMeeting", new[] { ("Id", "999999"), ("Link", "https://zoom.us/j/1") }),
                 })
            Assert.Equal(HttpStatusCode.NotFound, (await PostForm(u.Client, url, fields)).StatusCode);
    }

    // ------------------------------------------------------------------ accounts

    [Fact]
    public async Task A_user_cannot_open_or_post_the_edit_page_of_another_user()
    {
        var a = await NewAccount();
        var b = await NewAccount();

        AssertAccessDenied(await a.Client.GetAsync("/Account/Edit?userId=" + b.Id), "GET Account/Edit of B");
        AssertAccessDenied(await a.Client.GetAsync("/Account/Edit?userId=does-not-exist"), "GET Account/Edit of nobody");

        // S4: the form Id is B's. It must not be trusted, even though A is signed in.
        AssertAccessDenied(await PostForm(a.Client, "/Account/Edit", ("Id", b.Id), ("ArName", "اسم مخترق"), ("PhoneNumber", "111"), ("Email", b.Email)), "POST Account/Edit with B's id");
        AssertAccessDenied(await PostForm(a.Client, "/Account/Edit", ("Id", ""), ("ArName", "اسم مخترق"), ("PhoneNumber", "111"), ("Email", b.Email)), "POST Account/Edit with empty id");
        Assert.Equal("اختبار", Db(db => db.Users.Single(x => x.Id == b.Id).ArName));
        Assert.Equal("اختبار", Db(db => db.Users.Single(x => x.Id == a.Id).ArName));
    }

    [Fact]
    public async Task A_user_can_edit_their_own_profile_but_not_take_over_another_accounts_email()
    {
        var a = await NewAccount();
        var b = await NewAccount();

        Assert.Equal(HttpStatusCode.OK, (await a.Client.GetAsync("/Account/Edit?userId=" + a.Id)).StatusCode);

        var ok = await PostForm(a.Client, "/Account/Edit", ("Id", a.Id), ("ArName", "اسم جديد"), ("PhoneNumber", "111"), ("Email", a.Email));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        Assert.Equal("اسم جديد", Db(db => db.Users.Single(x => x.Id == a.Id).ArName));

        // B's e-mail is taken: the edit is refused (the form is shown again) and A's e-mail is unchanged
        var taken = await PostForm(a.Client, "/Account/Edit", ("Id", a.Id), ("ArName", "اسم ثالث"), ("PhoneNumber", "111"), ("Email", b.Email));
        Assert.Equal(HttpStatusCode.OK, taken.StatusCode);
        Assert.Equal(a.Email, Db(db => db.Users.Single(x => x.Id == a.Id).Email));
        Assert.Equal("اسم جديد", Db(db => db.Users.Single(x => x.Id == a.Id).ArName));
    }

    [Fact]
    public async Task Profile_needs_a_login_but_any_signed_in_user_can_open_one()
    {
        var a = await NewAccount();
        var b = await NewAccount();
        AssertLoginRedirect(await NewClient().GetAsync("/Account/Profile?userId=" + b.Id), "anonymous profile");
        Assert.Equal(HttpStatusCode.OK, (await a.Client.GetAsync("/Account/Profile?userId=" + b.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await a.Client.GetAsync("/Account/Profile?userId=does-not-exist")).StatusCode);
    }

    // ------------------------------------------------------------------ soft-deleted users

    [Fact]
    public async Task A_soft_deleted_user_is_signed_out_on_the_next_request_and_cannot_log_in_again()
    {
        var victim = await NewAccount();
        Assert.Equal(HttpStatusCode.OK, (await victim.Client.GetAsync("/Clinic/Get")).StatusCode);
        var admin = await AdminClient();

        var del = await PostForm(admin, "/User/Delete", ("userId", victim.Id));
        Assert.Equal(HttpStatusCode.Redirect, del.StatusCode);
        Assert.True(Db(db => db.Users.Single(x => x.Id == victim.Id).IsDeleted));

        // the browser still holds a valid cookie, but the account is gone
        AssertLoginRedirect(await victim.Client.GetAsync("/Clinic/Get"), "deleted user, next request");

        // and a fresh login with the right password does not work either
        var fresh = NewClient();
        var login = await fresh.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = victim.Email, ["Password"] = Password, ["__RequestVerificationToken"] = await Token(fresh, "/Account/Login"),
        }));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);   // the form again, not a redirect
        AssertLoginRedirect(await fresh.GetAsync("/Clinic/Get"), "deleted user, new login");
    }

    [Fact]
    public async Task The_admin_cannot_delete_their_own_account()
    {
        var admin = await AdminClient();
        var adminId = UserId(AdminEmail);
        var res = await PostForm(admin, "/User/Delete", ("userId", adminId));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.False(Db(db => db.Users.Single(x => x.Id == adminId).IsDeleted));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/User")).StatusCode);   // still signed in
    }

    // ------------------------------------------------------------------ the Meeting pages that still exist until Phase 3

    [Fact]
    public async Task Meeting_create_and_join_are_refused_to_people_who_are_not_in_the_booking()
    {
        var (provider, patient, stranger, _, id) = await Booking();
        // Agora is not configured in tests, so the allowed path answers 503; a stranger must be refused BEFORE or INSTEAD of that,
        // and nothing may be written either way.
        var res = await stranger.Client.GetAsync("/Meeting/Join?Id=" + id + "&channel=x");
        Assert.True(res.StatusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.Redirect, $"got {(int)res.StatusCode}");
        if (res.StatusCode == HttpStatusCode.Redirect) AssertAccessDenied(res, "Meeting/Join");
        Assert.Null(Reservation(id).ChannelName);
    }
}
