using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetRental.Migrations
{
    /// <inheritdoc />
    public partial class MultiVehicleContracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContractVehicles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContractId = table.Column<int>(type: "int", nullable: false),
                    VehicleId = table.Column<int>(type: "int", nullable: false),
                    AgreedPrice = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    DownPayment = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ClosedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReturnMeterReading = table.Column<int>(type: "int", nullable: true),
                    ClosingNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractVehicles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractVehicles_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContractVehicles_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Contracts] WHERE [Status] NOT IN (N'Active', N'Cancelled', N'Completed', N'CompletedOwnership'))
                    THROW 51000, N'Unknown contract status; migration stopped.', 1;
                INSERT INTO [ContractVehicles]
                    ([ContractId], [VehicleId], [AgreedPrice], [DownPayment], [Status], [ClosedDate], [ReturnMeterReading], [ClosingNotes], [ClosedBy])
                SELECT [Id], [VehicleId], [AgreedPrice], [DownPayment],
                    CASE [Status] WHEN N'Active' THEN N'Active' WHEN N'Cancelled' THEN N'Returned' ELSE N'Transferred' END,
                    COALESCE([ClosingDate], [OwnershipTransferDate]), [ReturnMeterReading], [ClosingNotes], [OwnershipApprovedBy]
                FROM [Contracts];
                IF EXISTS (SELECT [VehicleId] FROM [ContractVehicles] WHERE [Status] = N'Active' GROUP BY [VehicleId] HAVING COUNT(*) > 1)
                    THROW 51001, N'Vehicle has multiple active contracts; migration stopped.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Vehicles_VehicleId",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_VehicleId",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "VehicleId",
                table: "Contracts");

            migrationBuilder.CreateIndex(
                name: "IX_ContractVehicles_ContractId_VehicleId",
                table: "ContractVehicles",
                columns: new[] { "ContractId", "VehicleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractVehicles_VehicleId",
                table: "ContractVehicles",
                column: "VehicleId",
                unique: true,
                filter: "[Status] = N'Active'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Restoring the single-vehicle schema requires restoring a verified backup.");
        }
    }
}
