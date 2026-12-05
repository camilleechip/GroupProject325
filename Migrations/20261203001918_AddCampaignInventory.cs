using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupProject325.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                table: "MinorItem",
                type: "decimal(18, 2)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<int>(
                name: "CharacterId",
                table: "MinorItem",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CampaignId",
                table: "MinorItem",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CampaignInventoryId",
                table: "Items",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CampaignInventories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CampaignId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignInventories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignInventories_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MinorItem_CampaignId",
                table: "MinorItem",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_MinorItem_CharacterId",
                table: "MinorItem",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_CampaignInventoryId",
                table: "Items",
                column: "CampaignInventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignInventories_CampaignId",
                table: "CampaignInventories",
                column: "CampaignId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Items_CampaignInventories_CampaignInventoryId",
                table: "Items",
                column: "CampaignInventoryId",
                principalTable: "CampaignInventories",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MinorItem_Campaigns_CampaignId",
                table: "MinorItem",
                column: "CampaignId",
                principalTable: "Campaigns",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MinorItem_Characters_CharacterId",
                table: "MinorItem",
                column: "CharacterId",
                principalTable: "Characters",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Items_CampaignInventories_CampaignInventoryId",
                table: "Items");

            migrationBuilder.DropForeignKey(
                name: "FK_MinorItem_Campaigns_CampaignId",
                table: "MinorItem");

            migrationBuilder.DropForeignKey(
                name: "FK_MinorItem_Characters_CharacterId",
                table: "MinorItem");

            migrationBuilder.DropTable(
                name: "CampaignInventories");

            migrationBuilder.DropIndex(
                name: "IX_MinorItem_CampaignId",
                table: "MinorItem");

            migrationBuilder.DropIndex(
                name: "IX_MinorItem_CharacterId",
                table: "MinorItem");

            migrationBuilder.DropIndex(
                name: "IX_Items_CampaignInventoryId",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "CampaignInventoryId",
                table: "Items");

            migrationBuilder.AlterColumn<int>(
                name: "Quantity",
                table: "MinorItem",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18, 2)");

            migrationBuilder.AlterColumn<string>(
                name: "CharacterId",
                table: "MinorItem",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CampaignId",
                table: "MinorItem",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
