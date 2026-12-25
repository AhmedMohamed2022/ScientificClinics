using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScientificClinics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMoneyState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MoneyState",
                table: "clinicReservation",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Status 1 = Confirmed: treated as Released (2). Everything else stays None (0): nothing was ever taken.
            migrationBuilder.Sql("UPDATE [clinicReservation] SET [MoneyState] = 2 WHERE [ClinicReservationStatus] = 1;");
            migrationBuilder.Sql("UPDATE [clinicReservation] SET [IsPaid] = 0 WHERE [ClinicReservationStatus] <> 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "MoneyState", table: "clinicReservation");
        }
    }
}
