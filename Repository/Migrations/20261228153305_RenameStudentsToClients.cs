using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations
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
                name: "IX_Students_PayerId_LastName_FirstName",
                table: "Clients",
                newName: "IX_Clients_PayerId_LastName_FirstName");

            migrationBuilder.RenameColumn(
                name: "StudentId",
                table: "Specifications",
                newName: "ClientId");

            migrationBuilder.RenameIndex(
                name: "IX_Specifications_StudentId",
                table: "Specifications",
                newName: "IX_Specifications_ClientId");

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
                name: "IX_Clients_PayerId_LastName_FirstName",
                table: "Students",
                newName: "IX_Students_PayerId_LastName_FirstName");

            migrationBuilder.RenameColumn(
                name: "ClientId",
                table: "Specifications",
                newName: "StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_Specifications_ClientId",
                table: "Specifications",
                newName: "IX_Specifications_StudentId");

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
