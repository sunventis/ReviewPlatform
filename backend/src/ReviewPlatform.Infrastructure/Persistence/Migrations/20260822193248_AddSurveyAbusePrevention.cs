using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewPlatform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSurveyAbusePrevention : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SurveySessions_LocationId",
                table: "SurveySessions");

            migrationBuilder.DropIndex(
                name: "IX_SurveySessions_TouchpointId",
                table: "SurveySessions");

            migrationBuilder.AddColumn<string>(
                name: "DeviceIdentifierHash",
                table: "SurveySessions",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IpAddressHash",
                table: "SurveySessions",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SurveySessions_LocationId_DeviceIdentifierHash_CompletedAtUtc",
                table: "SurveySessions",
                columns: new[] { "LocationId", "DeviceIdentifierHash", "CompletedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SurveySessions_LocationId_IpAddressHash_CompletedAtUtc",
                table: "SurveySessions",
                columns: new[] { "LocationId", "IpAddressHash", "CompletedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SurveySessions_TouchpointId_DeviceIdentifierHash_CompletedAtUtc",
                table: "SurveySessions",
                columns: new[] { "TouchpointId", "DeviceIdentifierHash", "CompletedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SurveySessions_LocationId_DeviceIdentifierHash_CompletedAtUtc",
                table: "SurveySessions");

            migrationBuilder.DropIndex(
                name: "IX_SurveySessions_LocationId_IpAddressHash_CompletedAtUtc",
                table: "SurveySessions");

            migrationBuilder.DropIndex(
                name: "IX_SurveySessions_TouchpointId_DeviceIdentifierHash_CompletedAtUtc",
                table: "SurveySessions");

            migrationBuilder.DropColumn(
                name: "DeviceIdentifierHash",
                table: "SurveySessions");

            migrationBuilder.DropColumn(
                name: "IpAddressHash",
                table: "SurveySessions");

            migrationBuilder.CreateIndex(
                name: "IX_SurveySessions_LocationId",
                table: "SurveySessions",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_SurveySessions_TouchpointId",
                table: "SurveySessions",
                column: "TouchpointId");
        }
    }
}
