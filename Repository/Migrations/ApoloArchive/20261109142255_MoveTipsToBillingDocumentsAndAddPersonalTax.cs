using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations.ApoloArchive
{
    /// <inheritdoc />
    public partial class MoveTipsToBillingDocumentsAndAddPersonalTax : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "IrpfPercent",
                table: "BillingDocuments",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Tip",
                table: "BillingDocuments",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("UPDATE BillingDocuments SET Tip = IFNULL((SELECT SUM(Tip) FROM Lessons WHERE Lessons.BillingDocumentId = BillingDocuments.Id), 0);");

            migrationBuilder.AddColumn<decimal>(
                name: "PriceRounding",
                table: "Lessons",
                type: "TEXT",
                nullable: false,
                defaultValue: 0.5m);

            migrationBuilder.DropColumn(
                name: "Tip",
                table: "Lessons");

            migrationBuilder.AlterColumn<int>(
                name: "DurationMinutes",
                table: "Specification",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Tip",
                table: "Lessons",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.DropColumn(
                name: "PriceRounding",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "IrpfPercent",
                table: "BillingDocuments");

            migrationBuilder.DropColumn(
                name: "Tip",
                table: "BillingDocuments");

            migrationBuilder.AlterColumn<int>(
                name: "DurationMinutes",
                table: "Specification",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
