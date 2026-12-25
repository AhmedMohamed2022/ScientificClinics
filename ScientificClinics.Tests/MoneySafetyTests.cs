using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.Reservations;
using ScientificClinics.Domain.Entities;
using Xunit;

namespace ScientificClinics.Tests;

/// <summary>Phase 3a: money and booking states. Refused cases first; every one asserts that no money moved.</summary>
[Collection("App")]
public class MoneySafetyTests : AppTestBase
{
    public MoneySafetyTests(SqlServerAppFactory factory) : base(factory) { }

    private ApplicationUser User(string id) => Db(db => db.Users.AsNoTracking().Single(u => u.Id == id));
    private decimal Balance(string id) => User(id).Balance ?? 0m;
    private decimal Holding(string id) => User(id).HoldingBalance ?? 0m;
    private ClinicReservation Row(int id) => Db(db => db.clinicReservation.AsNoTracking().Single(r => r.Id == id));
    private int Count(int clinicId) => Db(db => db.clinicReservation.Count(r => r.ClinicId == clinicId));

    // the seeded schedule is Monday 09:00-17:00
    private static DateTime NextMonday()
    {
        var d = DateTime.Today.AddDays(2);
        while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(1);
        return d;
    }

    private static Task<HttpResponseMessage> Book(HttpClient c, int clinicId, string fee = "5", string start = "09:00 AM", string minutes = "30") =>
        PostForm(c, "/ClinicReservation/Create",
            ("ClinicId", clinicId.ToString()), ("AppointmentDate", NextMonday().ToString("yyyy-MM-dd")), ("ConsultationTimeinMinutes", minutes),
            ("StartTime", start), ("EndTime", "05:00 PM"), ("FeesConsultationTimeinMinutes", fee));

    private static Task<HttpResponseMessage> Post(HttpClient c, string action, int id, params (string, string)[] more) =>
        PostForm(c, "/ClinicReservation/" + action, new[] { ("Id", id.ToString()) }.Concat(more).ToArray());

    private async Task<(TestUser Provider, TestUser Patient, int ClinicId)> Market(decimal balance = 100m)
    {
        var provider = await NewAccount();
        var patient = await NewAccount();
        var (clinicId, _) = SeedClinic(provider.Id);
        SetBalance(patient.Id, balance);
        return (provider, patient, clinicId);
    }

    private async Task<int> Booked(TestUser patient, int clinicId)
    {
        Assert.Equal(HttpStatusCode.Redirect, (await Book(patient.Client, clinicId)).StatusCode);
        return Db(db => db.clinicReservation.Where(r => r.ClinicId == clinicId).Max(r => r.Id));
    }

    [Fact]
    public async Task Booking_is_refused_without_balance_on_your_own_clinic_and_on_an_unverified_or_deleted_clinic()
    {
        var (provider, patient, clinicId) = await Market(balance: 4m);
        await Book(patient.Client, clinicId);
        SetBalance(provider.Id, 100m);
        await Book(provider.Client, clinicId);
        SetBalance(patient.Id, 100m);
        await Book(patient.Client, clinicId, minutes: "45");
        Db(db => { db.tblClinic.Single(c => c.Id == clinicId).IsVerified = false; db.SaveChanges(); return 0; });
        await Book(patient.Client, clinicId);
        Db(db => { db.tblClinic.Single(c => c.Id == clinicId).IsDeleted = true; db.SaveChanges(); return 0; });
        Assert.Equal(HttpStatusCode.NotFound, (await Book(patient.Client, clinicId)).StatusCode);

        Assert.Equal(0, Count(clinicId));
        Assert.Equal(100m, Balance(patient.Id));
        Assert.Equal(0m, Holding(patient.Id));
        Assert.Equal(100m, Balance(provider.Id));
    }

    [Fact]
    public async Task The_server_sets_the_price_and_end_time_and_holds_the_money()
    {
        var (_, patient, clinicId) = await Market();
        int id = await Booked(patient, clinicId);
        var first = Row(id);
        Assert.Equal(5m, first.FeesConsultationTimeinMinutes);
        Assert.Equal(new TimeOnly(9, 30), first.endTime);
        Assert.Equal("Held", first.MoneyState.ToString());
        Assert.Equal(95m, Balance(patient.Id));
        Assert.Equal(5m, Holding(patient.Id));

        // a tampered negative fee changes nothing, and the taken slot is not offered again
        await Book(patient.Client, clinicId, fee: "-1000", start: "09:00 AM");
        Assert.Equal(1, Count(clinicId));
        await Book(patient.Client, clinicId, fee: "-1000", start: "09:30 AM");
        Assert.Equal(2, Count(clinicId));
        Assert.Equal(90m, Balance(patient.Id));
        Assert.Equal(10m, Holding(patient.Id));
    }

    [Fact]
    public async Task A_cancelled_unanswered_or_future_booking_cannot_be_finished_or_refunded()
    {
        var (provider, patient, clinicId) = await Market();
        var admin = await AdminClient();
        int unanswered = SeedReservation(clinicId, patient.Id, days: -2);
        int future = SeedReservation(clinicId, patient.Id, approved: true);
        int rejected = await Booked(patient, clinicId);
        await Post(provider.Client, "Approved", rejected, ("approved", "false"));

        foreach (var id in new[] { unanswered, future, rejected })
        {
            await Post(provider.Client, "Finish", id);
            await Post(admin, "Finish2", id);
        }
        await Post(admin, "Finish1", rejected);

        Assert.NotEqual("Confirmed", Row(unanswered).ClinicReservationStatus.ToString());
        Assert.NotEqual("Confirmed", Row(future).ClinicReservationStatus.ToString());
        Assert.Equal("Cancelled", Row(rejected).ClinicReservationStatus.ToString());
        Assert.Equal("Returned", Row(rejected).MoneyState.ToString());
        Assert.Equal(100m, Balance(patient.Id));
        Assert.Equal(0m, Holding(patient.Id));
        Assert.Equal(0m, Balance(provider.Id));
    }

    [Fact]
    public async Task Money_is_paid_once_and_refunded_once_even_when_the_requests_are_repeated_in_parallel()
    {
        var (provider, patient, clinicId) = await Market();
        var admin = await AdminClient();
        int id = await Booked(patient, clinicId);
        await Post(provider.Client, "Approved", id, ("approved", "true"));

        await Task.WhenAll(Post(admin, "Finish1", id), Post(admin, "Finish1", id), Post(admin, "Finish1", id));
        Assert.Equal(95m, Balance(patient.Id));
        Assert.Equal(0m, Holding(patient.Id));
        Assert.Equal(5m, Balance(provider.Id));

        await Post(admin, "Cancel2", id);   // a completed booking cannot be cancelled
        Assert.Equal("Confirmed", Row(id).ClinicReservationStatus.ToString());

        await Task.WhenAll(Post(admin, "Finish2", id), Post(admin, "Finish2", id), Post(admin, "Finish2", id));
        Assert.Equal("Refunded", Row(id).MoneyState.ToString());
        Assert.Equal(100m, Balance(patient.Id));
        Assert.Equal(0m, Balance(provider.Id));
    }

    [Fact]
    public async Task Cancelling_returns_the_hold_exactly_once()
    {
        var (provider, patient, clinicId) = await Market();
        int id = await Booked(patient, clinicId);
        await Task.WhenAll(Post(patient.Client, "Cancel1", id), Post(provider.Client, "Cancel1", id));
        await Post(patient.Client, "Cancel1", id);
        Assert.Equal(100m, Balance(patient.Id));
        Assert.Equal(0m, Holding(patient.Id));
    }

    [Fact]
    public async Task Patient_cannot_cancel_an_accepted_booking_inside_48_hours_and_a_complaint_stops_the_provider_finishing()
    {
        var (provider, patient, clinicId) = await Market();
        int soon = SeedReservation(clinicId, patient.Id, approved: true, days: 1);
        await Post(patient.Client, "Cancel1", soon);
        Assert.Equal("Pending", Row(soon).ClinicReservationStatus.ToString());

        int past = SeedReservation(clinicId, patient.Id, approved: true, days: -2);
        await PostForm(patient.Client, "/ClinicReservation/UserComplaint", ("id", past.ToString()), ("complaint", "x"));
        await Post(provider.Client, "Finish", past);
        Assert.Equal("Pending", Row(past).ClinicReservationStatus.ToString());
        Assert.Equal(100m, Balance(patient.Id));
    }

    [Fact]
    public async Task Unanswered_requests_expire_and_the_hold_goes_back()
    {
        var (_, patient, clinicId) = await Market();
        int id = await Booked(patient, clinicId);
        Db(db => { db.clinicReservation.Single(r => r.Id == id).AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-2)); db.SaveChanges(); return 0; });

        using var scope = Factory.Services.CreateScope();
        var jobs = scope.ServiceProvider.GetRequiredService<IReservationJobs>();
        await jobs.ExpireUnansweredAsync();
        await jobs.ExpireUnansweredAsync();

        Assert.Equal("Cancelled", Row(id).ClinicReservationStatus.ToString());
        Assert.Equal(100m, Balance(patient.Id));
        Assert.Equal(0m, Holding(patient.Id));
    }

    [Fact]
    public async Task Private_details_and_unverified_clinics_are_hidden_from_other_people()
    {
        var (provider, patient, clinicId) = await Market();
        var anonymous = NewClient();

        Assert.DoesNotContain(provider.Email, await (await patient.Client.GetAsync("/Account/Profile?userId=" + provider.Id)).Content.ReadAsStringAsync());
        Assert.DoesNotContain(provider.Email, await (await anonymous.GetAsync("/Clinic/Details/" + clinicId)).Content.ReadAsStringAsync());
        Assert.Contains(provider.Email, await (await provider.Client.GetAsync("/Account/Profile?userId=" + provider.Id)).Content.ReadAsStringAsync());

        Db(db => { db.tblClinic.Single(c => c.Id == clinicId).IsVerified = false; db.SaveChanges(); return 0; });
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/Clinic/Details/" + clinicId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await patient.Client.GetAsync("/Clinic/Details/" + clinicId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await provider.Client.GetAsync("/Clinic/Details/" + clinicId)).StatusCode);
    }
}

public class MeetingLinkPolicyTests
{
    [Theory]
    [InlineData("https://zoom.us.evil.com/j/1")]
    [InlineData("https://evilzoom.us/j/1")]
    [InlineData("https://evil.com/?u=zoom.us")]
    [InlineData("https://zoom.us@evil.com/j/1")]
    [InlineData("http://zoom.us/j/1")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://zoom.us:8443/j/1")]
    public void Refuses_other_hosts_and_schemes(string link) => Assert.False(MeetingLinkPolicy.TryNormalize(link, out _));

    [Theory]
    [InlineData("https://zoom.us/j/1")]
    [InlineData("https://us02web.zoom.us/j/1?pwd=a")]
    [InlineData("meet.google.com/abc-defg-hij")]
    public void Accepts_zoom_and_meet(string link) => Assert.True(MeetingLinkPolicy.TryNormalize(link, out _));
}
