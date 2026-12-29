using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations.ApoloArchive
{
    /// <inheritdoc />
    public partial class RenameLessonsToSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Lessons",
                newName: "Sessions");

            migrationBuilder.RenameIndex(
                name: "IX_Lessons_BillingDocumentId",
                table: "Sessions",
                newName: "IX_Sessions_BillingDocumentId");

            migrationBuilder.RenameIndex(
                name: "IX_Lessons_StudentId",
                table: "Sessions",
                newName: "IX_Sessions_StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Sessions",
                newName: "Lessons");

            migrationBuilder.RenameIndex(
                name: "IX_Sessions_BillingDocumentId",
                table: "Lessons",
                newName: "IX_Lessons_BillingDocumentId");

            migrationBuilder.RenameIndex(
                name: "IX_Sessions_StudentId",
                table: "Lessons",
                newName: "IX_Lessons_StudentId");
        }
    }
}
