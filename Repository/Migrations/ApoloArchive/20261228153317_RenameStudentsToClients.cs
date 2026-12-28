using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations.ApoloArchive
{
    /// <inheritdoc />
    public partial class RenameStudentsToClients : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Students",
                newName: "Clients");

            migrationBuilder.RenameIndex(
                name: "IX_Students_PayerId",
                table: "Clients",
                newName: "IX_Clients_PayerId");

            migrationBuilder.RenameColumn(
                name: "StudentId",
                table: "Specification",
                newName: "ClientId");

            migrationBuilder.RenameIndex(
                name: "IX_Specification_StudentId",
                table: "Specification",
                newName: "IX_Specification_ClientId");

            migrationBuilder.RenameColumn(
                name: "StudentId",
                table: "Sessions",
                newName: "ClientId");

            migrationBuilder.RenameIndex(
                name: "IX_Sessions_StudentId",
                table: "Sessions",
                newName: "IX_Sessions_ClientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Clients",
                newName: "Students");

            migrationBuilder.RenameIndex(
                name: "IX_Clients_PayerId",
                table: "Students",
                newName: "IX_Students_PayerId");

            migrationBuilder.RenameColumn(
                name: "ClientId",
                table: "Specification",
                newName: "StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_Specification_ClientId",
                table: "Specification",
                newName: "IX_Specification_StudentId");

            migrationBuilder.RenameColumn(
                name: "ClientId",
                table: "Sessions",
                newName: "StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_Sessions_ClientId",
                table: "Sessions",
                newName: "IX_Sessions_StudentId");
        }
    }
}
