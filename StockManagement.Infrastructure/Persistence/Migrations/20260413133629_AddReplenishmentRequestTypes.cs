using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReplenishmentRequestTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Suppliers_SupplierId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Users_RequestedByUserId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Warehouses_WarehouseId",
                table: "ReplenishmentRequests");

            migrationBuilder.RenameColumn(
                name: "WarehouseId",
                table: "ReplenishmentRequests",
                newName: "TargetWarehouseId");

            migrationBuilder.RenameIndex(
                name: "IX_ReplenishmentRequests_WarehouseId_Status",
                table: "ReplenishmentRequests",
                newName: "IX_ReplenishmentRequests_TargetWarehouseId_Status");

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedByUserId",
                table: "ReplenishmentRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedOnUtc",
                table: "ReplenishmentRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceWarehouseId",
                table: "ReplenishmentRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "ReplenishmentRequests",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ReplenishmentRequests_ApprovedByUserId",
                table: "ReplenishmentRequests",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReplenishmentRequests_SourceWarehouseId",
                table: "ReplenishmentRequests",
                column: "SourceWarehouseId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Suppliers_SupplierId",
                table: "ReplenishmentRequests",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Users_ApprovedByUserId",
                table: "ReplenishmentRequests",
                column: "ApprovedByUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Users_RequestedByUserId",
                table: "ReplenishmentRequests",
                column: "RequestedByUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Warehouses_SourceWarehouseId",
                table: "ReplenishmentRequests",
                column: "SourceWarehouseId",
                principalTable: "Warehouses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Warehouses_TargetWarehouseId",
                table: "ReplenishmentRequests",
                column: "TargetWarehouseId",
                principalTable: "Warehouses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Suppliers_SupplierId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Users_ApprovedByUserId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Users_RequestedByUserId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Warehouses_SourceWarehouseId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReplenishmentRequests_Warehouses_TargetWarehouseId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReplenishmentRequests_ApprovedByUserId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReplenishmentRequests_SourceWarehouseId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropColumn(
                name: "ApprovedOnUtc",
                table: "ReplenishmentRequests");

            migrationBuilder.DropColumn(
                name: "SourceWarehouseId",
                table: "ReplenishmentRequests");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ReplenishmentRequests");

            migrationBuilder.RenameColumn(
                name: "TargetWarehouseId",
                table: "ReplenishmentRequests",
                newName: "WarehouseId");

            migrationBuilder.RenameIndex(
                name: "IX_ReplenishmentRequests_TargetWarehouseId_Status",
                table: "ReplenishmentRequests",
                newName: "IX_ReplenishmentRequests_WarehouseId_Status");

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Suppliers_SupplierId",
                table: "ReplenishmentRequests",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Users_RequestedByUserId",
                table: "ReplenishmentRequests",
                column: "RequestedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ReplenishmentRequests_Warehouses_WarehouseId",
                table: "ReplenishmentRequests",
                column: "WarehouseId",
                principalTable: "Warehouses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
