using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupProject325.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonalInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "Quantity",
                table: "MinorItem",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18, 2)");

            migrationBuilder.AddColumn<Guid>(
                name: "UserInventoryId",
                table: "MinorItem",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UserInventoryId",
                table: "Items",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MinorItem_UserInventoryId",
                table: "MinorItem",
                column: "UserInventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_UserInventoryId",
                table: "Items",
                column: "UserInventoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Items_UserInventories_UserInventoryId",
                table: "Items",
                column: "UserInventoryId",
                principalTable: "UserInventories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_MinorItem_UserInventories_UserInventoryId",
                table: "MinorItem",
                column: "UserInventoryId",
                principalTable: "UserInventories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Items_UserInventories_UserInventoryId",
                table: "Items");

            migrationBuilder.DropForeignKey(
                name: "FK_MinorItem_UserInventories_UserInventoryId",
                table: "MinorItem");

            migrationBuilder.DropIndex(
                name: "IX_MinorItem_UserInventoryId",
                table: "MinorItem");

            migrationBuilder.DropIndex(
                name: "IX_Items_UserInventoryId",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "UserInventoryId",
                table: "MinorItem");

            migrationBuilder.DropColumn(
                name: "UserInventoryId",
                table: "Items");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                table: "MinorItem",
                type: "decimal(18, 2)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER");
        }
    }
}
