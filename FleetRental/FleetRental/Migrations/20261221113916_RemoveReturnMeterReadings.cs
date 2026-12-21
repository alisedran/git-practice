using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetRental.Migrations
{
    /// <inheritdoc />
    public partial class RemoveReturnMeterReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReturnMeterReading",
                table: "ContractVehicles");

            migrationBuilder.DropColumn(
                name: "ReturnMeterReading",
                table: "Contracts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReturnMeterReading",
                table: "ContractVehicles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnMeterReading",
                table: "Contracts",
                type: "int",
                nullable: true);
        }
    }
}
