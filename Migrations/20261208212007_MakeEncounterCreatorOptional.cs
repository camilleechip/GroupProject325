using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroupProject325.Migrations
{
    /// <inheritdoc />
    public partial class MakeEncounterCreatorOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Encounters_Users_CreatedByUserId",
                table: "Encounters");

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "Encounters",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddForeignKey(
                name: "FK_Encounters_Users_CreatedByUserId",
                table: "Encounters",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Encounters_Users_CreatedByUserId",
                table: "Encounters");

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "Encounters",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Encounters_Users_CreatedByUserId",
                table: "Encounters",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
