using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PcUpgradeChecker.Web.Migrations
{
    /// <inheritdoc />
    public partial class RenameTdpWToMaxPowerW : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TdpW",
                table: "Cpus",
                newName: "MaxPowerW");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MaxPowerW",
                table: "Cpus",
                newName: "TdpW");
        }
    }
}
