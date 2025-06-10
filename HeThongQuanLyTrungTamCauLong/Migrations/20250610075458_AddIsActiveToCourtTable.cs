using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NETZONE_BackEnd.Migrations
{
    /// <inheritdoc />
    public partial class AddIsActiveToCourtTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Courts",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Courts");
        }
    }
}
