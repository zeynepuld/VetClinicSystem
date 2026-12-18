using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinicSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddVetPhotoAndBio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Bio",
                table: "Vets",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoPath",
                table: "Vets",
                type: "nvarchar(260)",
                maxLength: 260,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bio",
                table: "Vets");

            migrationBuilder.DropColumn(
                name: "PhotoPath",
                table: "Vets");
        }
    }
}
