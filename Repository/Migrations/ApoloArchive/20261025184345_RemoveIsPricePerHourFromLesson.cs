using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations.ApoloArchive
{
    /// <inheritdoc />
    public partial class RemoveIsPricePerHourFromLesson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Lessons SET DurationMinutes = NULL WHERE IsPricePerHour = 0;");

            migrationBuilder.DropColumn(
                name: "IsPricePerHour",
                table: "Lessons");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPricePerHour",
                table: "Lessons",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE Lessons SET IsPricePerHour = 1 WHERE DurationMinutes IS NOT NULL;");
        }
    }
}
