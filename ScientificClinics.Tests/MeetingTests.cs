using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ScientificClinics.Application.Reservations;
using ScientificClinics.Domain.Entities;
using Xunit;

namespace ScientificClinics.Tests;

/// <summary>Phase 3b: the built-in room. Refused cases first. The factory configures FAKE Agora values.</summary>
[Collection("App")]
public class MeetingTests : AppTestBase
{
    public MeetingTests(SqlServerAppFactory factory) : base(factory) { }

    private ClinicReservation Row(int id) => Db(db => db.clinicReservation.AsNoTracking().Single(r => r.Id == id));
    private Meeting? Attendance(int id) => Db(db => db.Meetings.AsNoTracking().FirstOrDefault(m => m.ReservationId == id));
    private decimal Balance(string userId) => Db(db => db.Users.AsNoTracking().Single(u => u.Id == userId).Balance ?? 0m);

    // Moves a booking so that it starts the given number of minutes from now, on the application's clock.
    private void StartsIn(int id, int minutes)
    {
        var start = Factory.Services.GetRequiredService<ClinicClock>().Now.AddMinutes(minutes);
        Db(db =>
        {
            var r = db.clinicReservation.Single(x => x.Id == id);
            r.AppointmentDate = DateOnly.FromDateTime(start);
            r.startTime = TimeOnly.FromDateTime(start);
            r.endTime = r.startTime.AddMinutes(30);
            db.SaveChanges();
            return 0;
        });
    }

    private async Task<(TestUser Provider, TestUser Patient, TestUser Stranger, int Id)> Accepted()
    {
        var provider = await NewAccount();
        var patient = await NewAccount();
        var stranger = await NewAccount();
        var (clinicId, _) = SeedClinic(provider.Id);
        SetBalance(patient.Id, 100m);
        return (provider, patient, stranger, SeedReservation(clinicId, patient.Id, approved: true));
    }

    private static Task<HttpResponseMessage> UseAgora(HttpClient c, int id) => PostForm(c, "/ClinicReservation/UseAgora", ("Id", id.ToString()));
    private static Task<HttpResponseMessage> Joined(HttpClient c, int id) => PostForm(c, "/Meeting/Joined/" + id);
    private static async Task<string> Page(HttpClient c, int id) => await (await c.GetAsync("/Meeting/Room/" + id)).Content.ReadAsStringAsync();

    private async Task Settle()
    {
        using var scope = Factory.Services.CreateScope();
        var jobs = scope.ServiceProvider.GetRequiredService<IReservationJobs>();
        await jobs.SettleAgoraAsync();
        await jobs.SettleAgoraAsync();
    }

    [Fact]
    public async Task Only_the_provider_chooses_the_room_and_only_the_two_parties_enter_it()
    {
        var (provider, patient, stranger, id) = await Accepted();
        await UseAgora(patient.Client, id);
        await UseAgora(stranger.Client, id);
        Assert.Null(Row(id).AgoraChannel);

        await UseAgora(provider.Client, id);
        Assert.StartsWith("sc-" + id + "-", Row(id).AgoraChannel);
        StartsIn(id, 0);

        foreach (var outsider in new[] { stranger.Client, await AdminClient() })
        {
            AssertAccessDenied(await outsider.GetAsync("/Meeting/Room/" + id), "Room");
            AssertAccessDenied(await Joined(outsider, id), "Joined");
        }
        Assert.Null(Attendance(id)!.ProviderJoinedAt);
        Assert.Null(Attendance(id)!.PatientJoinedAt);

        var page = await Page(patient.Client, id);
        Assert.Contains(Row(id).AgoraChannel!, page);
        Assert.DoesNotContain(new string('b', 32), page);   // the certificate

        Assert.Equal(HttpStatusCode.OK, (await Joined(patient.Client, id)).StatusCode);
        Assert.NotNull(Attendance(id)!.PatientJoinedAt);
        Assert.Null(Attendance(id)!.ProviderJoinedAt);
    }

    [Fact]
    public async Task No_token_outside_the_window_and_the_type_is_locked_once_the_room_opened()
    {
        var (provider, patient, _, id) = await Accepted();
        await UseAgora(provider.Client, id);
        var channel = Row(id).AgoraChannel!;

        foreach (var minutes in new[] { 60, -120 })
        {
            StartsIn(id, minutes);
            Assert.DoesNotContain(channel, await Page(patient.Client, id));
            Assert.Equal(HttpStatusCode.Conflict, (await Joined(patient.Client, id)).StatusCode);
        }

        StartsIn(id, 0);
        await PostForm(provider.Client, "/ClinicReservation/CreateMeeting", ("Id", id.ToString()), ("Link", "https://zoom.us/j/1"));
        Assert.Equal(channel, Row(id).AgoraChannel);
        Assert.Null(Row(id).MeetingUrl);
    }

    [Fact]
    public async Task Absent_provider_means_the_patient_is_refunded_and_a_present_provider_is_paid_once()
    {
        var (provider, patient, _, absent) = await Accepted();
        await UseAgora(provider.Client, absent);
        StartsIn(absent, -120);
        await PostForm(provider.Client, "/ClinicReservation/Finish", ("Id", absent.ToString()));
        Assert.Equal("Pending", Row(absent).ClinicReservationStatus.ToString());
        await Settle();
        Assert.Equal("Cancelled", Row(absent).ClinicReservationStatus.ToString());
        Assert.Equal(100m, Balance(patient.Id));
        Assert.Equal(0m, Balance(provider.Id));

        var (provider2, patient2, _, attended) = await Accepted();
        await UseAgora(provider2.Client, attended);
        StartsIn(attended, 0);
        await Joined(provider2.Client, attended);
        await Settle();
        Assert.Equal("Pending", Row(attended).ClinicReservationStatus.ToString());   // room still open
        StartsIn(attended, -120);
        await Settle();
        Assert.Equal("Confirmed", Row(attended).ClinicReservationStatus.ToString());
        Assert.Equal(90m, Balance(patient2.Id));
        Assert.Equal(10m, Balance(provider2.Id));
    }

    [Fact]
    public async Task A_complaint_stops_automatic_settlement()
    {
        var (provider, patient, _, id) = await Accepted();
        await UseAgora(provider.Client, id);
        await PostForm(patient.Client, "/ClinicReservation/UserComplaint", ("id", id.ToString()), ("complaint", "x"));
        StartsIn(id, -120);
        await Settle();
        Assert.Equal("Pending", Row(id).ClinicReservationStatus.ToString());
        Assert.Equal(100m, Balance(patient.Id));
    }
}
