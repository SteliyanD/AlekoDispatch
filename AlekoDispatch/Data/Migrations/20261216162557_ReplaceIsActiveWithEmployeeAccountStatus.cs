using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlekoDispatch.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceIsActiveWithEmployeeAccountStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "EmployeeProfiles");

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "EmployeeProfiles",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "EmployeeProfiles");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "EmployeeProfiles",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
