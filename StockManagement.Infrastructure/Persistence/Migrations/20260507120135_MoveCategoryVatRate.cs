using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveCategoryVatRate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "VatRate",
                table: "Categories",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 20m);

            migrationBuilder.Sql("""
                UPDATE c
                SET c.VatRate = p.VatRate
                FROM Categories c
                OUTER APPLY (
                    SELECT TOP (1) VatRate
                    FROM Products p
                    WHERE p.CategoryId = c.Id
                    ORDER BY p.CreatedOnUtc, p.Id
                ) p
                WHERE p.VatRate IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "VatRate",
                table: "Products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "VatRate",
                table: "Products",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 20m);

            migrationBuilder.Sql("""
                UPDATE p
                SET p.VatRate = c.VatRate
                FROM Products p
                INNER JOIN Categories c ON c.Id = p.CategoryId;
                """);

            migrationBuilder.DropColumn(
                name: "VatRate",
                table: "Categories");
        }
    }
}
