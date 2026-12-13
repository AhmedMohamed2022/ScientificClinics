using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScientificClinics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class editreservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeTaken",
                table: "clinicReservation");

            migrationBuilder.AddColumn<bool>(
                name: "Approved",
                table: "clinicReservation",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Approved",
                table: "clinicReservation");

            migrationBuilder.AddColumn<int>(
                name: "TimeTaken",
                table: "clinicReservation",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
