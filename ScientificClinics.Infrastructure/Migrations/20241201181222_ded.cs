using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScientificClinics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClinicNote",
                table: "clinicReservation");

            migrationBuilder.DropColumn(
                name: "ClinicReservationCommunicationMethod",
                table: "clinicReservation");

            migrationBuilder.DropColumn(
                name: "PatientNote",
                table: "clinicReservation");

            migrationBuilder.AddColumn<bool>(
                name: "Rated",
                table: "clinicReservation",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rated",
                table: "clinicReservation");

            migrationBuilder.AddColumn<string>(
                name: "ClinicNote",
                table: "clinicReservation",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClinicReservationCommunicationMethod",
                table: "clinicReservation",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PatientNote",
                table: "clinicReservation",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }
    }
}
