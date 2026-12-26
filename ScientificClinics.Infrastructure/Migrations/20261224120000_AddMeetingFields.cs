using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScientificClinics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMeetingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "MeetingProvider", table: "clinicReservation", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<string>(name: "MeetingUrl", table: "clinicReservation", type: "nvarchar(500)", maxLength: 500, nullable: true);
            migrationBuilder.AddColumn<string>(name: "AgoraChannel", table: "clinicReservation", type: "nvarchar(64)", maxLength: 64, nullable: true);

            // A value with a dot or slash is a link (1 = External).
            migrationBuilder.Sql(@"UPDATE [clinicReservation] SET [MeetingProvider] = 1,
    [MeetingUrl] = LEFT(CASE WHEN [ChannelName] LIKE '%://%' THEN [ChannelName] ELSE 'https://' + [ChannelName] END, 500)
    WHERE [ChannelName] LIKE '%.%' OR [ChannelName] LIKE '%/%';");
            // Anything else was an Agora channel (2). The old random names could repeat, so each gets a new one.
            migrationBuilder.Sql(@"UPDATE [clinicReservation] SET [MeetingProvider] = 2,
    [AgoraChannel] = CONCAT('sc-', [Id], '-', REPLACE(CONVERT(varchar(36), NEWID()), '-', ''))
    WHERE [MeetingProvider] = 0 AND [ChannelName] IS NOT NULL AND LTRIM(RTRIM([ChannelName])) <> '';");

            migrationBuilder.DropColumn(name: "ChannelName", table: "clinicReservation");

            // Plain SQL on purpose: DropTable + CreateTable of the same name in one migration makes EF's SQL Server
            // generator throw KeyNotFoundException '(Meetings, )'.
            migrationBuilder.Sql(@"DROP TABLE [Meetings];");
            migrationBuilder.Sql(@"CREATE TABLE [Meetings] (
    [ReservationId] int NOT NULL,
    [ProviderJoinedAt] datetime2 NULL,
    [ProviderLeftAt] datetime2 NULL,
    [PatientJoinedAt] datetime2 NULL,
    [PatientLeftAt] datetime2 NULL,
    CONSTRAINT [PK_Meetings] PRIMARY KEY ([ReservationId]),
    CONSTRAINT [FK_Meetings_clinicReservation_ReservationId] FOREIGN KEY ([ReservationId])
        REFERENCES [clinicReservation] ([Id]) ON DELETE CASCADE
);");

            // Only upcoming accepted Agora bookings are tracked. Old ones have no attendance data and must never be
            // settled automatically.
            migrationBuilder.Sql(@"INSERT INTO [Meetings] ([ReservationId]) SELECT [Id] FROM [clinicReservation]
    WHERE [MeetingProvider] = 2 AND [ClinicReservationStatus] = 0 AND [Approved] = 1 AND [AppointmentDate] > CAST(GETDATE() AS date);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP TABLE [Meetings];");
            migrationBuilder.Sql(@"CREATE TABLE [Meetings] (
    [Id] int NOT NULL IDENTITY(1,1),
    [HosterUID] nvarchar(max) NOT NULL,
    [GuastUID] nvarchar(max) NULL,
    [channel] nvarchar(max) NOT NULL,
    [HosterJointime] datetime2 NOT NULL,
    [GuastJointime] datetime2 NULL,
    [GuastdelayInSeconds] int NOT NULL,
    [IsHosterLeave] bit NOT NULL,
    [IsGuastLeave] bit NOT NULL,
    CONSTRAINT [PK_Meetings] PRIMARY KEY ([Id])
);");

            migrationBuilder.AddColumn<string>(name: "ChannelName", table: "clinicReservation", type: "nvarchar(max)", nullable: true);
            migrationBuilder.Sql("UPDATE [clinicReservation] SET [ChannelName] = COALESCE([MeetingUrl], [AgoraChannel]);");
            migrationBuilder.DropColumn(name: "MeetingProvider", table: "clinicReservation");
            migrationBuilder.DropColumn(name: "MeetingUrl", table: "clinicReservation");
            migrationBuilder.DropColumn(name: "AgoraChannel", table: "clinicReservation");
        }
    }
}
