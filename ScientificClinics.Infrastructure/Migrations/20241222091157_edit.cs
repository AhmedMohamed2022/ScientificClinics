using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScientificClinics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class edit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MeetingLink",
                table: "clinicReservation",
                newName: "ChannelName");

            migrationBuilder.AddColumn<bool>(
                name: "ReminderSent",
                table: "clinicReservation",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TimeTaken",
                table: "clinicReservation",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReminderSent",
                table: "clinicReservation");

            migrationBuilder.DropColumn(
                name: "TimeTaken",
                table: "clinicReservation");

            migrationBuilder.RenameColumn(
                name: "ChannelName",
                table: "clinicReservation",
                newName: "MeetingLink");
        }
    }
}
