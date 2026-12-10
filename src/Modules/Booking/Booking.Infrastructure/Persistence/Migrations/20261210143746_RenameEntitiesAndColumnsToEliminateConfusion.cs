using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booking.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameEntitiesAndColumnsToEliminateConfusion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "GeneralSeats", schema: "booking");

            migrationBuilder.RenameColumn(
                name: "SeatId",
                schema: "booking",
                table: "DedicatedSeats",
                newName: "CatalogSeatId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_DedicatedSeats_EventId_SeatId",
                schema: "booking",
                table: "DedicatedSeats",
                newName: "IX_DedicatedSeats_EventId_CatalogSeatId"
            );

            migrationBuilder.CreateTable(
                name: "GeneralAdmission",
                schema: "booking",
                columns: table => new
                {
                    Id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<long>(type: "bigint", nullable: false),
                    CatalogSectionId = table.Column<long>(type: "bigint", nullable: false),
                    TotalSeats = table.Column<int>(type: "int", nullable: false),
                    AvailableSeats = table.Column<int>(type: "int", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneralAdmission", x => x.Id);
                    table.CheckConstraint(
                        "CK_GeneralAdmissions_Availability",
                        "[AvailableSeats] >= 0 AND [AvailableSeats] <= [TotalSeats]"
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_GeneralAdmission_EventId_CatalogSectionId",
                schema: "booking",
                table: "GeneralAdmission",
                columns: new[] { "EventId", "CatalogSectionId" },
                unique: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "GeneralAdmission", schema: "booking");

            migrationBuilder.RenameColumn(
                name: "CatalogSeatId",
                schema: "booking",
                table: "DedicatedSeats",
                newName: "SeatId"
            );

            migrationBuilder.RenameIndex(
                name: "IX_DedicatedSeats_EventId_CatalogSeatId",
                schema: "booking",
                table: "DedicatedSeats",
                newName: "IX_DedicatedSeats_EventId_SeatId"
            );

            migrationBuilder.CreateTable(
                name: "GeneralSeats",
                schema: "booking",
                columns: table => new
                {
                    Id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AvailableSeats = table.Column<int>(type: "int", nullable: false),
                    EventId = table.Column<long>(type: "bigint", nullable: false),
                    SectionId = table.Column<long>(type: "bigint", nullable: false),
                    TotalSeats = table.Column<int>(type: "int", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneralSeats", x => x.Id);
                    table.CheckConstraint(
                        "CK_GeneralSeats_Availability",
                        "[AvailableSeats] >= 0 AND [AvailableSeats] <= [TotalSeats]"
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_GeneralSeats_EventId_SectionId",
                schema: "booking",
                table: "GeneralSeats",
                columns: new[] { "EventId", "SectionId" },
                unique: true
            );
        }
    }
}
