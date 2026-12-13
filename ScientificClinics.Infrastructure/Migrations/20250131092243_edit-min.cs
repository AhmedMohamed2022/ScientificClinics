using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScientificClinics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class editmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Meetings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HosterUID = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    GuastUID = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    channel = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HosterJointime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuastJointime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuastdelayInSeconds = table.Column<int>(type: "int", nullable: false),
                    IsHosterLeave = table.Column<bool>(type: "bit", nullable: false),
                    IsGuastLeave = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meetings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Meetings");
        }
    }
}
