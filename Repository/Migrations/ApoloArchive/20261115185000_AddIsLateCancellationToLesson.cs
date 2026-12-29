using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations.ApoloArchive
{
    /// <inheritdoc />
    public partial class AddIsLateCancellationToLesson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLateCancellation",
                table: "Lessons",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsLateCancellation",
                table: "Lessons");
        }
    }
}
